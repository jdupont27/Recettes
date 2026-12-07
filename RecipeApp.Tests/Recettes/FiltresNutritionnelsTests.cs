using NSubstitute;
using RecipeApp.Application.Recettes.Queries.RechercherRecettes;
using RecipeApp.Domain.Entities;
using RecipeApp.Domain.Interfaces;

namespace RecipeApp.Tests.Recettes;

public class FiltresNutritionnelsTests
{
    [Fact]
    public async Task Rechercher_TransmetLesFiltresNutritionnelsAuDepot()
    {
        var depot = Substitute.For<IRecetteRepository>();
        depot.RechercherAsync(Arg.Any<FiltreRecette>(), Arg.Any<CancellationToken>())
            .Returns((Enumerable.Empty<Recette>(), 0));
        var handler = new RechercherRecettesQueryHandler(depot);

        await handler.Handle(new RechercherRecettesQuery { CaloriesMaxParPortion = 500, ProteinesMinParPortion = 20 }, CancellationToken.None);

        await depot.Received(1).RechercherAsync(
            Arg.Is<FiltreRecette>(f => f.CaloriesMaxParPortion == 500 && f.ProteinesMinParPortion == 20),
            Arg.Any<CancellationToken>());
    }
}
