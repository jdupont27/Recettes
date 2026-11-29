using NSubstitute;
using RecipeApp.Application.Recettes.Queries.RechercherRecettes;
using RecipeApp.Domain.Interfaces;
using RecipeApp.Tests.Utilitaires;

namespace RecipeApp.Tests.Recettes;

public class RechercherRecettesQueryHandlerTests
{
    [Fact]
    public async Task Handle_QuandLeDepotRetourneDesResultats_LesConvertitEnPage()
    {
        var recette = FabriquesTests.CreerRecette(titre: "Crêpes");
        var depot = Substitute.For<IRecetteRepository>();
        depot.RechercherAsync(Arg.Any<FiltreRecette>(), Arg.Any<CancellationToken>())
            .Returns((new[] { recette }.AsEnumerable(), 1));
        var handler = new RechercherRecettesQueryHandler(depot);

        var resultat = await handler.Handle(new RechercherRecettesQuery
        {
            TexteLibre = "crêpes",
            Page = 1,
            TaillePage = 12
        }, CancellationToken.None);

        Assert.Equal(1, resultat.Total);
        Assert.Equal(1, resultat.Page);
        Assert.Equal(12, resultat.TaillePage);
        var element = Assert.Single(resultat.Elements);
        Assert.Equal("Crêpes", element.Titre);
        await depot.Received(1).RechercherAsync(
            Arg.Is<FiltreRecette>(f => f.TexteLibre == "crêpes" && f.Page == 1),
            Arg.Any<CancellationToken>());
    }
}
