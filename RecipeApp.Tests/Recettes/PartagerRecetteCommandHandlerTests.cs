using NSubstitute;
using RecipeApp.Application.Recettes.Commands.PartagerRecette;
using RecipeApp.Domain.Interfaces;
using RecipeApp.Tests.Utilitaires;

namespace RecipeApp.Tests.Recettes;

public class PartagerRecetteCommandHandlerTests
{
    [Fact]
    public async Task Handle_QuandLAuteurPartage_EnregistreLePartage()
    {
        var auteurId = Guid.NewGuid();
        var inviteId = Guid.NewGuid();
        var recette = FabriquesTests.CreerRecette(auteurId: auteurId);
        var recettes = Substitute.For<IRecetteRepository>();
        recettes.ObtenirParIdAsync(recette.Id, Arg.Any<CancellationToken>()).Returns(recette);
        var unites = FabriquesTests.CreerUnitesDeTravail(recettes);
        var handler = new PartagerRecetteCommandHandler(unites);

        await handler.Handle(new PartagerRecetteCommand(recette.Id, inviteId, auteurId), CancellationToken.None);

        await recettes.Received(1).PartagerAvecAsync(recette.Id, inviteId, Arg.Any<CancellationToken>());
        await unites.Received(1).SauvegarderAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_QuandUnAutreUtilisateurPartage_LeveUnauthorizedAccessException()
    {
        var recette = FabriquesTests.CreerRecette(auteurId: Guid.NewGuid());
        var recettes = Substitute.For<IRecetteRepository>();
        recettes.ObtenirParIdAsync(recette.Id, Arg.Any<CancellationToken>()).Returns(recette);
        var handler = new PartagerRecetteCommandHandler(FabriquesTests.CreerUnitesDeTravail(recettes));

        var exception = await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            handler.Handle(new PartagerRecetteCommand(recette.Id, Guid.NewGuid(), Guid.NewGuid()), CancellationToken.None));

        Assert.Contains("Seul l'auteur peut partager", exception.Message, StringComparison.Ordinal);
        await recettes.DidNotReceive().PartagerAvecAsync(Arg.Any<Guid>(), Arg.Any<Guid>(), Arg.Any<CancellationToken>());
    }
}
