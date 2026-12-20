using MediatR;
using NSubstitute;
using RecipeApp.Application.Common.Behaviours;
using RecipeApp.Application.Common.Limitation;
using RecipeApp.Application.DTOs;
using RecipeApp.Application.Exceptions;
using RecipeApp.Application.Interfaces;
using RecipeApp.Application.Vision.Commands.ExtraireIngredients;

namespace RecipeApp.Tests.Limitation;

public class LimiteurAppelsIATests
{
    private sealed class HorlogeManuelle : TimeProvider
    {
        public DateTimeOffset Maintenant { get; set; } = new(2026, 12, 6, 12, 0, 0, TimeSpan.Zero);
        public override DateTimeOffset GetUtcNow() => Maintenant;
    }

    [Fact]
    public void Consommer_JusquALaLimite_PuisBloque()
    {
        var limiteur = new LimiteurAppelsIA(new HorlogeManuelle());

        for (var i = 0; i < 3; i++)
            Assert.Null(limiteur.Consommer(PolitiqueLimiteIA.Video, "u1"));

        var delai = limiteur.Consommer(PolitiqueLimiteIA.Video, "u1");
        Assert.NotNull(delai);
        Assert.True(delai > TimeSpan.Zero);
    }

    [Fact]
    public void Consommer_ApresLaFenetre_EstDeNouveauPermis()
    {
        var horloge = new HorlogeManuelle();
        var limiteur = new LimiteurAppelsIA(horloge);
        for (var i = 0; i < 10; i++)
            limiteur.Consommer(PolitiqueLimiteIA.Photo, "u1");
        Assert.NotNull(limiteur.Consommer(PolitiqueLimiteIA.Photo, "u1"));

        horloge.Maintenant = horloge.Maintenant.AddMinutes(1);

        Assert.Null(limiteur.Consommer(PolitiqueLimiteIA.Photo, "u1"));
    }

    [Fact]
    public void Consommer_LesUtilisateursOntChacunLeurQuota()
    {
        var limiteur = new LimiteurAppelsIA(new HorlogeManuelle());
        for (var i = 0; i < 3; i++)
            limiteur.Consommer(PolitiqueLimiteIA.Video, "u1");

        Assert.Null(limiteur.Consommer(PolitiqueLimiteIA.Video, "u2"));
    }

    [Fact]
    public async Task Behaviour_QuandLaLimiteEstDepassee_LeveUneExceptionSansAppelerLeHandler()
    {
        var limiteur = new LimiteurAppelsIA(new HorlogeManuelle());
        var behaviour = new LimitationAppelsIABehaviour<ExtraireIngredientsCommand, RecetteExtraiteDto>(
            limiteur, Substitute.For<ICurrentUserService>());
        var commande = new ExtraireIngredientsCommand { DemandeurId = Guid.NewGuid() };
        var appels = 0;
        RequestHandlerDelegate<RecetteExtraiteDto> suivant = () => { appels++; return Task.FromResult(new RecetteExtraiteDto()); };

        for (var i = 0; i < 10; i++)
            await behaviour.Handle(commande, suivant, CancellationToken.None);

        await Assert.ThrowsAsync<LimiteAppelsIADepasseeException>(() =>
            behaviour.Handle(commande, suivant, CancellationToken.None));
        Assert.Equal(10, appels);
    }
}
