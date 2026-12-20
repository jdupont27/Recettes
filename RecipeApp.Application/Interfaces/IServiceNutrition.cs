using RecipeApp.Application.DTOs;

namespace RecipeApp.Application.Interfaces;

/// <summary>Estime la valeur nutritive d'une recette (par portion).</summary>
public interface IServiceNutrition
{
    /// <summary>
    /// Retourne l'estimation par portion, ou <c>null</c> si le service n'a pas pu produire de résultat exploitable.
    /// </summary>
    Task<ValeurNutritiveDto?> EstimerAsync(
        string titre,
        int nombrePortions,
        IReadOnlyList<IngredientDto> ingredients,
        CancellationToken annulation = default);
}
