using NSubstitute;
using RecipeApp.Application.Interfaces;
using RecipeApp.Application.Recettes.Commands.SupprimerRecette;
using RecipeApp.Domain.Interfaces;
using RecipeApp.Tests.Utilitaires;

namespace RecipeApp.Tests.Recettes;

public class SupprimerRecetteCommandHandlerTests
{
    [Fact]
    public async Task Handle_QuandLAuteurSupprime_SupprimeLaRecetteEtLImage()
    {
        var auteurId = Guid.NewGuid();
        var recette = FabriquesTests.CreerRecette(auteurId: auteurId, cheminImage: "https://bucket/recettes/photo.jpg");
        var recettes = Substitute.For<IRecetteRepository>();
        recettes.ObtenirParIdAsync(recette.Id, Arg.Any<CancellationToken>()).Returns(recette);
        var unites = FabriquesTests.CreerUnitesDeTravail(recettes);
        var fichiers = Substitute.For<IServiceFichiers>();
        var handler = new SupprimerRecetteCommandHandler(unites, fichiers);

        await handler.Handle(new SupprimerRecetteCommand(recette.Id, auteurId), CancellationToken.None);

        await fichiers.Received(1).SupprimerImageAsync("https://bucket/recettes/photo.jpg", Arg.Any<CancellationToken>());
        await recettes.Received(1).SupprimerAsync(recette.Id, Arg.Any<CancellationToken>());
        await unites.Received(1).SauvegarderAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_QuandUnAutreUtilisateurSupprime_LeveUnauthorizedAccessException()
    {
        var recette = FabriquesTests.CreerRecette(auteurId: Guid.NewGuid());
        var recettes = Substitute.For<IRecetteRepository>();
        recettes.ObtenirParIdAsync(recette.Id, Arg.Any<CancellationToken>()).Returns(recette);
        var fichiers = Substitute.For<IServiceFichiers>();
        var handler = new SupprimerRecetteCommandHandler(FabriquesTests.CreerUnitesDeTravail(recettes), fichiers);

        var exception = await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            handler.Handle(new SupprimerRecetteCommand(recette.Id, Guid.NewGuid()), CancellationToken.None));

        Assert.Contains("autorisé à supprimer", exception.Message, StringComparison.Ordinal);
        await recettes.DidNotReceive().SupprimerAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>());
    }
}
