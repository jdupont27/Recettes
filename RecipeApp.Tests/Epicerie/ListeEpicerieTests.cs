using System.Globalization;
using RecipeApp.Application.Common.Epicerie;
using RecipeApp.Application.DTOs;
using RecipeApp.Domain.Enums;

namespace RecipeApp.Tests.Epicerie;

public class ListeEpicerieTests
{
    private static readonly CultureInfo FrCa = new("fr-CA");

    private static IngredientDto I(string nom, decimal quantite, UniteIngredient unite) => new() { Nom = nom, Quantite = quantite, Unite = unite };

    private static ArticleEpicerie Article(IReadOnlyList<ArticleEpicerie> liste, string nom)
        => liste.Single(a => ListeEpicerie.Normaliser(a.Nom) == ListeEpicerie.Normaliser(nom));

    [Fact]
    public void Construire_AdditionneLesMemesIngredientsDeRecettesDifferentes()
    {
        var liste = ListeEpicerie.Construire(
        [
            new RecettePourEpicerie("Crêpes", [I("Farine", 1, UniteIngredient.Tasse), I("Œufs", 2, UniteIngredient.Unite)]),
            new RecettePourEpicerie("Gâteau", [I("farine", 2, UniteIngredient.Tasse), I("œufs", 3, UniteIngredient.Unite)])
        ], FrCa);

        Assert.Equal("3 tasses", Article(liste, "farine").Quantite);
        Assert.Equal("5", Article(liste, "oeufs").Quantite);
        Assert.Equal(new[] { "Crêpes", "Gâteau" }, Article(liste, "farine").Recettes);
    }

    [Fact]
    public void Construire_ConvertitLesVolumesEntreEux()
    {
        var liste = ListeEpicerie.Construire(
        [
            new RecettePourEpicerie("A", [I("Lait", 1, UniteIngredient.Tasse)]),
            new RecettePourEpicerie("B", [I("Lait", 250, UniteIngredient.Millilitres)])
        ], FrCa);

        Assert.Equal("500 ml", Article(liste, "lait").Quantite);
    }

    [Fact]
    public void Construire_AppliqueLeFacteurDePortions()
    {
        var liste = ListeEpicerie.Construire(
            [new RecettePourEpicerie("A", [I("Beurre", 100, UniteIngredient.Grammes)], Facteur: 2.5m)], FrCa);

        Assert.Equal("250 g", Article(liste, "beurre").Quantite);
    }

    [Fact]
    public void Construire_GardeLesFamillesDUnitesSeparees()
    {
        var liste = ListeEpicerie.Construire(
        [
            new RecettePourEpicerie("A", [I("Tomates", 3, UniteIngredient.Unite)]),
            new RecettePourEpicerie("B", [I("Tomates", 1.2m, UniteIngredient.Kilogrammes)])
        ], FrCa);

        Assert.Equal("3 + 1,2 kg", Article(liste, "tomates").Quantite);
    }

    [Fact]
    public void Construire_AuGout()
    {
        var liste = ListeEpicerie.Construire(
        [
            new RecettePourEpicerie("A", [I("Sel", 0, UniteIngredient.AuGout)]),
            new RecettePourEpicerie("B", [I("Poivre", 0, UniteIngredient.AuGout), I("Poivre", 1, UniteIngredient.CuillereThe)])
        ], FrCa);

        Assert.Equal("au goût", Article(liste, "sel").Quantite);
        Assert.Equal("1 c. à thé (+ au goût)", Article(liste, "poivre").Quantite);
    }

    [Fact]
    public void EnTexte_UneLigneParArticle()
    {
        var texte = ListeEpicerie.EnTexte([new ArticleEpicerie("Farine", "3 tasses", ["A"]), new ArticleEpicerie("Sel", "", ["A"])]);
        Assert.Equal("- 3 tasses Farine\n- Sel\n", texte);
    }
}
