using RecipeApp.Application.Common.Nutrition;
using RecipeApp.Application.DTOs;
using RecipeApp.Domain.Enums;

namespace RecipeApp.Tests.Nutrition;

public class EmpreinteNutritionTests
{
    private static List<IngredientDto> Ingredients(decimal quantiteFarine = 250) =>
    [
        new() { Nom = "Farine", Quantite = quantiteFarine, Unite = UniteIngredient.Grammes, Ordre = 1 },
        new() { Nom = "Sucre", Quantite = 1, Unite = UniteIngredient.Tasse, Ordre = 2 }
    ];

    [Fact]
    public void Calculer_MemesDonnees_MemeEmpreinte()
        => Assert.Equal(EmpreinteNutrition.Calculer(4, Ingredients()), EmpreinteNutrition.Calculer(4, Ingredients()));

    [Fact]
    public void Calculer_IgnoreLaCasseEtLesEspacesDuNom()
    {
        var autres = Ingredients();
        autres[0].Nom = "  FARINE ";
        Assert.Equal(EmpreinteNutrition.Calculer(4, Ingredients()), EmpreinteNutrition.Calculer(4, autres));
    }

    [Fact]
    public void Calculer_QuantiteDifferente_EmpreinteDifferente()
        => Assert.NotEqual(EmpreinteNutrition.Calculer(4, Ingredients()), EmpreinteNutrition.Calculer(4, Ingredients(300)));

    [Fact]
    public void Calculer_PortionsDifferentes_EmpreinteDifferente()
        => Assert.NotEqual(EmpreinteNutrition.Calculer(4, Ingredients()), EmpreinteNutrition.Calculer(6, Ingredients()));
}
