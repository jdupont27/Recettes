using NSubstitute;
using RecipeApp.Application.Recettes.Commands.GenererLienPartage;
using RecipeApp.Domain.Interfaces;
using RecipeApp.Tests.Utilitaires;

namespace RecipeApp.Tests.Recettes;

public class GenererLienPartageCommandHandlerTests
{
    [Fact]
    public async Task Handle_QuandLAuteurDemandeUnLien_GenereOuReutiliseLeJeton()
    {
        var auteurId = Guid.NewGuid();
        var recette = FabriquesTests.CreerRecette(auteurId: auteurId, lienSecret: null);
        var recettes = Substitute.For<IRecetteRepository>();
        recettes.ObtenirParIdAsync(recette.Id, Arg.Any<CancellationToken>()).Returns(recette);
        recettes.ModifierAsync(recette, Arg.Any<CancellationToken>()).Returns(recette);
        var unites = FabriquesTests.CreerUnitesDeTravail(recettes);
        var handler = new GenererLienPartageCommandHandler(unites);

        var premier = await handler.Handle(new GenererLienPartageCommand(recette.Id, auteurId), CancellationToken.None);
        var second = await handler.Handle(new GenererLienPartageCommand(recette.Id, auteurId), CancellationToken.None);

        Assert.False(string.IsNullOrEmpty(premier));
        Assert.Equal(premier, second);
        await unites.Received(2).SauvegarderAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_QuandUnAutreUtilisateurDemandeUnLien_LeveUnauthorizedAccessException()
    {
        var recette = FabriquesTests.CreerRecette(auteurId: Guid.NewGuid());
        var recettes = Substitute.For<IRecetteRepository>();
        recettes.ObtenirParIdAsync(recette.Id, Arg.Any<CancellationToken>()).Returns(recette);
        var handler = new GenererLienPartageCommandHandler(FabriquesTests.CreerUnitesDeTravail(recettes));

        var exception = await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            handler.Handle(new GenererLienPartageCommand(recette.Id, Guid.NewGuid()), CancellationToken.None));

        Assert.Contains("Seul l'auteur peut générer un lien", exception.Message, StringComparison.Ordinal);
    }
}
