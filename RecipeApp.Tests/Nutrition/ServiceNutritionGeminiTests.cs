using RecipeApp.Application.DTOs;
using RecipeApp.Domain.Enums;
using RecipeApp.Infrastructure.Services;

namespace RecipeApp.Tests.Nutrition;

public class ServiceNutritionGeminiTests
{
    [Fact]
    public void Interpreter_JsonComplet_RetourneLesValeurs()
    {
        var resultat = ServiceNutritionGemini.Interpreter("""
            {"portionGrammes": 180, "calories": 312.456, "lipides": 12, "proteines": "8,5",
             "sodium": 420, "vitamineD": null, "remarques": "Pâte brisée maison supposée."}
            """);

        Assert.NotNull(resultat);
        Assert.Equal(180m, resultat!.PortionGrammes);
        Assert.Equal(312.46m, resultat.Calories);
        Assert.Equal(8.5m, resultat.Proteines);
        Assert.Equal(420m, resultat.Sodium);
        Assert.Null(resultat.VitamineD);
        Assert.Equal("Pâte brisée maison supposée.", resultat.Remarques);
    }

    [Fact]
    public void Interpreter_JsonEntoureDeBalisesMarkdown_EstAccepte()
    {
        var resultat = ServiceNutritionGemini.Interpreter("```json\n{\"calories\": 100}\n```");
        Assert.Equal(100m, resultat!.Calories);
    }

    [Fact]
    public void Interpreter_ValeurNegative_EstIgnoree()
    {
        var resultat = ServiceNutritionGemini.Interpreter("""{"calories": 200, "sucres": -3}""");
        Assert.Null(resultat!.Sucres);
    }

    [Fact]
    public void Interpreter_SansMacronutriments_RetourneNull()
        => Assert.Null(ServiceNutritionGemini.Interpreter("""{"sodium": 10}"""));

    [Fact]
    public void ConstruirePrompt_ContientLesIngredientsEtLesPortions()
    {
        var prompt = ServiceNutritionGemini.ConstruirePrompt("Tarte", 6, new List<IngredientDto>
        {
            new() { Nom = "farine", Quantite = 250, Unite = UniteIngredient.Grammes, Ordre = 1 },
            new() { Nom = "sel", Unite = UniteIngredient.AuGout, Ordre = 2 }
        });

        Assert.Contains("Nombre de portions : 6", prompt);
        Assert.Contains("250 g farine", prompt);
        Assert.Contains("sel (au goût)", prompt);
    }
}
