using RecipeApp.Application.Common.Import;
using RecipeApp.Domain.Enums;

namespace RecipeApp.Tests.Import;

public class AnalyseurLigneIngredientTests
{
    [Theory]
    [InlineData("250 g de farine", 250, UniteIngredient.Grammes, "farine")]
    [InlineData("1 ½ tasse de lait", 1.5, UniteIngredient.Tasse, "lait")]
    [InlineData("1/2 cup sugar", 0.5, UniteIngredient.Tasse, "sugar")]
    [InlineData("2 c. à soupe d'huile d'olive", 2, UniteIngredient.CuillereSoupe, "huile d'olive")]
    [InlineData("1 c. à thé de sel", 1, UniteIngredient.CuillereThe, "sel")]
    [InlineData("2 tbsp butter", 2, UniteIngredient.CuillereSoupe, "butter")]
    [InlineData("3 œufs", 3, UniteIngredient.Unite, "œufs")]
    [InlineData("2 gousses d'ail", 2, UniteIngredient.Unite, "gousses d'ail")]
    [InlineData("1 tasse (250 ml) de bouillon", 1, UniteIngredient.Tasse, "bouillon")]
    [InlineData("1,5 kg de bœuf", 1.5, UniteIngredient.Kilogrammes, "bœuf")]
    [InlineData("2 à 3 carottes", 2, UniteIngredient.Unite, "carottes")]
    [InlineData("1 pincée de muscade", 1, UniteIngredient.Pincee, "muscade")]
    [InlineData("1 lime", 1, UniteIngredient.Unite, "lime")]
    public void Analyser_ExtraitQuantiteUniteEtNom(string ligne, double quantite, UniteIngredient unite, string nom)
    {
        var ingredient = AnalyseurLigneIngredient.Analyser(ligne);

        Assert.Equal((decimal)quantite, ingredient.Quantite);
        Assert.Equal(unite, ingredient.Unite);
        Assert.Equal(nom, ingredient.Nom);
    }

    [Fact]
    public void Analyser_SansQuantiteAuGout()
    {
        var ingredient = AnalyseurLigneIngredient.Analyser("Sel et poivre au goût");

        Assert.Equal(UniteIngredient.AuGout, ingredient.Unite);
        Assert.Equal("Sel et poivre", ingredient.Nom);
    }

    [Fact]
    public void Analyser_SansQuantite_GardeLeTexteCommeNom()
    {
        var ingredient = AnalyseurLigneIngredient.Analyser("Persil frais haché");

        Assert.Equal(0, ingredient.Quantite);
        Assert.Equal("Persil frais haché", ingredient.Nom);
    }
}
