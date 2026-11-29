using NSubstitute;
using RecipeApp.Application.Interfaces;
using RecipeApp.Application.Recettes.Commands.ModifierRecette;
using RecipeApp.Domain.Enums;
using RecipeApp.Domain.Interfaces;
using RecipeApp.Tests.Utilitaires;

namespace RecipeApp.Tests.Recettes;

public class ModifierRecetteCommandHandlerTests
{
    [Fact]
    public async Task Handle_QuandLAuteurModifie_MetAJourLeTitre()
    {
        var auteurId = Guid.NewGuid();
        var recette = FabriquesTests.CreerRecette(auteurId: auteurId, titre: "Ancien titre");
        var recettes = Substitute.For<IRecetteRepository>();
        recettes.ObtenirParIdAsync(recette.Id, Arg.Any<CancellationToken>()).Returns(recette);
        var unites = FabriquesTests.CreerUnitesDeTravail(recettes);
        var handler = new ModifierRecetteCommandHandler(unites, Substitute.For<IServiceFichiers>());

        var resultat = await handler.Handle(new ModifierRecetteCommand
        {
            Id = recette.Id,
            AuteurId = auteurId,
            Titre = "Nouveau titre",
            Visibilite = Visibilite.Privee,
            NombrePortions = 4
        }, CancellationToken.None);

        Assert.Equal("Nouveau titre", resultat.Titre);
        await unites.Received(1).RemplacerCollectionsRecetteAsync(
            recette.Id, Arg.Any<IList<RecipeApp.Domain.Entities.Ingredient>>(),
            Arg.Any<IList<RecipeApp.Domain.Entities.EtapeRecette>>(), Arg.Any<CancellationToken>());
        await unites.Received(1).SauvegarderAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_QuandUnAutreUtilisateurModifie_LeveUnauthorizedAccessException()
    {
        var recette = FabriquesTests.CreerRecette(auteurId: Guid.NewGuid());
        var recettes = Substitute.For<IRecetteRepository>();
        recettes.ObtenirParIdAsync(recette.Id, Arg.Any<CancellationToken>()).Returns(recette);
        var handler = new ModifierRecetteCommandHandler(
            FabriquesTests.CreerUnitesDeTravail(recettes),
            Substitute.For<IServiceFichiers>());

        var exception = await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            handler.Handle(new ModifierRecetteCommand
            {
                Id = recette.Id,
                AuteurId = Guid.NewGuid(),
                Titre = "Intrusion",
                Visibilite = Visibilite.Privee
            }, CancellationToken.None));

        Assert.Contains("autorisé à modifier", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Handle_QuandLaRecetteEstIntrouvable_LeveKeyNotFoundException()
    {
        var recettes = Substitute.For<IRecetteRepository>();
        recettes.ObtenirParIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns((RecipeApp.Domain.Entities.Recette?)null);
        var handler = new ModifierRecetteCommandHandler(
            FabriquesTests.CreerUnitesDeTravail(recettes),
            Substitute.For<IServiceFichiers>());

        await Assert.ThrowsAsync<KeyNotFoundException>(() =>
            handler.Handle(new ModifierRecetteCommand
            {
                Id = Guid.NewGuid(),
                AuteurId = Guid.NewGuid(),
                Titre = "Absente"
            }, CancellationToken.None));
    }
}
