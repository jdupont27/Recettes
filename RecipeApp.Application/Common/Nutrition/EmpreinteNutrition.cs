using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using RecipeApp.Application.DTOs;
using RecipeApp.Domain.Entities;
using RecipeApp.Domain.Enums;

namespace RecipeApp.Application.Common.Nutrition;

/// <summary>
/// Calcule une empreinte stable des données qui influencent la valeur nutritive
/// (ingrédients et nombre de portions). Sert à savoir si l'estimation en cache est encore valide.
/// </summary>
public static class EmpreinteNutrition
{
    public static string Calculer(Recette recette) => Calculer(
        recette.NombrePortions,
        recette.Ingredients.Select(i => (i.Nom, i.Quantite, i.Unite, i.Ordre)));

    public static string Calculer(int nombrePortions, IEnumerable<IngredientDto> ingredients) => Calculer(
        nombrePortions,
        ingredients.Select(i => (i.Nom, i.Quantite, i.Unite, i.Ordre)));

    private static string Calculer(int nombrePortions, IEnumerable<(string Nom, decimal Quantite, UniteIngredient Unite, int Ordre)> ingredients)
    {
        var texte = new StringBuilder();
        texte.Append("portions=").Append(nombrePortions.ToString(CultureInfo.InvariantCulture)).Append('\n');

        foreach (var (nom, quantite, unite, _) in ingredients
                     .OrderBy(i => i.Ordre)
                     .ThenBy(i => i.Nom, StringComparer.Ordinal))
        {
            texte.Append(nom.Trim().ToLowerInvariant())
                 .Append('|').Append(quantite.ToString("0.###", CultureInfo.InvariantCulture))
                 .Append('|').Append(unite.ToString())
                 .Append('\n');
        }

        var octets = SHA256.HashData(Encoding.UTF8.GetBytes(texte.ToString()));
        return Convert.ToHexString(octets).ToLowerInvariant();
    }
}
