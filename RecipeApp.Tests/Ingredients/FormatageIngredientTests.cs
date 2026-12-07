using System.Globalization;
using RecipeApp.Application.Common.Ingredients;
using RecipeApp.Domain.Enums;

namespace RecipeApp.Tests.Ingredients;

public class FormatageIngredientTests
{
    private static readonly CultureInfo FrCa = new("fr-CA");

    [Theory]
    [InlineData(250, 4, 8, 500)]
    [InlineData(1, 4, 2, 0.5)]
    [InlineData(3, 6, 6, 3)]
    [InlineData(2, 0, 4, 2)]
    public void MettreAEchelle_EstProportionnel(decimal quantite, int origine, int voulues, decimal attendu)
        => Assert.Equal(attendu, FormatageIngredient.MettreAEchelle(quantite, origine, voulues));

    [Theory]
    [InlineData(0.5, UniteIngredient.Tasse, "½ tasse")]
    [InlineData(1.5, UniteIngredient.Tasse, "1 ½ tasses")]
    [InlineData(0.333, UniteIngredient.CuillereThe, "⅓ c. à thé")]
    [InlineData(2, UniteIngredient.Unite, "2")]
    [InlineData(0.75, UniteIngredient.Unite, "¾")]
    [InlineData(250, UniteIngredient.Grammes, "250 g")]
    [InlineData(1.25, UniteIngredient.Kilogrammes, "1,25 kg")]
    [InlineData(12.6, UniteIngredient.Millilitres, "13 ml")]
    [InlineData(5, UniteIngredient.AuGout, "au goût")]
    [InlineData(8, UniteIngredient.Onces, "8 oz")]
    [InlineData(2, UniteIngredient.Pincee, "2 pincées")]
    public void Formater_ProduitUnTexteLisible(decimal quantite, UniteIngredient unite, string attendu)
        => Assert.Equal(attendu, FormatageIngredient.Formater(quantite, unite, FrCa));

    [Fact]
    public void Formater_QuantiteSansFractionProche_AfficheUnDecimal()
        => Assert.Equal("1,45 tasses", FormatageIngredient.Formater(1.45m, UniteIngredient.Tasse, FrCa));

    [Fact]
    public void Formater_QuantiteNulle_RetourneVide()
        => Assert.Equal(string.Empty, FormatageIngredient.Formater(0, UniteIngredient.Grammes, FrCa));
}
