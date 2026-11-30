using NSubstitute;
using RecipeApp.Application.Recettes.Queries.ObtenirCategories;
using RecipeApp.Application.Recettes.Queries.ObtenirEtiquettes;
using RecipeApp.Domain.Entities;
using RecipeApp.Domain.Interfaces;

namespace RecipeApp.Tests.Recettes;

public class ObtenirCategoriesEtEtiquettesQueryHandlerTests
{
    [Fact]
    public async Task ObtenirCategories_RetourneLaListeDesCategories()
    {
        var depot = Substitute.For<ICategorieRepository>();
        depot.ObtenirToutesAsync(Arg.Any<CancellationToken>()).Returns(new[]
        {
            new Categorie { Id = Guid.NewGuid(), Nom = "Dessert" }
        });
        var handler = new ObtenirCategoriesQueryHandler(depot);

        var resultat = await handler.Handle(new ObtenirCategoriesQuery(), CancellationToken.None);

        var categorie = Assert.Single(resultat);
        Assert.Equal("Dessert", categorie.Nom);
    }

    [Fact]
    public async Task ObtenirEtiquettes_RetourneLaListeDesEtiquettes()
    {
        var depot = Substitute.For<IEtiquetteRepository>();
        depot.ObtenirToutesAsync(Arg.Any<CancellationToken>()).Returns(new[]
        {
            new Etiquette { Id = Guid.NewGuid(), Nom = "Végétarien" }
        });
        var handler = new ObtenirEtiquettesQueryHandler(depot);

        var resultat = await handler.Handle(new ObtenirEtiquettesQuery(), CancellationToken.None);

        var etiquette = Assert.Single(resultat);
        Assert.Equal("Végétarien", etiquette.Nom);
    }
}
