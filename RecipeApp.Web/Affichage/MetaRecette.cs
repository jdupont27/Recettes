using RecipeApp.Application.DTOs;
using RecipeApp.Domain.Enums;

namespace RecipeApp.Web.Affichage;

/// <summary>
/// Petits textes d'affichage communs aux cartes et aux fiches de recettes.
/// </summary>
public static class MetaRecette
{
    /// <summary>« 75 min · 8 portions · Facile »</summary>
    public static string Resume(RecetteDto recette)
    {
        var morceaux = new List<string>();
        var duree = recette.TempsPreparation + recette.TempsCuisson;
        if (duree > 0)
            morceaux.Add($"{duree} min");
        morceaux.Add(recette.NombrePortions == 1 ? "1 portion" : $"{recette.NombrePortions} portions");
        morceaux.Add(Difficulte(recette.Difficulte));
        return string.Join(" · ", morceaux);
    }

    /// <summary>La surligne d'une recette : sa première catégorie, sinon son type de cuisine.</summary>
    public static string? Rubrique(RecetteDto recette)
    {
        var categorie = recette.Categories.FirstOrDefault()?.Nom;
        if (!string.IsNullOrWhiteSpace(categorie))
            return categorie;
        return string.IsNullOrWhiteSpace(recette.TypeCuisine) ? null : recette.TypeCuisine;
    }

    /// <summary>Première lettre du titre, affichée en grand quand la recette n'a pas de photo.</summary>
    public static string Initiale(string? titre) =>
        string.IsNullOrWhiteSpace(titre) ? "?" : titre.Trim()[..1].ToUpperInvariant();

    public static string Difficulte(Difficulte difficulte) => difficulte switch
    {
        Domain.Enums.Difficulte.Facile => "Facile",
        Domain.Enums.Difficulte.Moyen => "Moyen",
        Domain.Enums.Difficulte.Difficile => "Difficile",
        _ => difficulte.ToString()
    };

    public static string Quantite(decimal quantite, UniteIngredient unite)
    {
        var qStr = quantite > 0 ? $"{quantite:G29} " : "";
        var uStr = unite switch
        {
            UniteIngredient.Tasse => "tasse(s)",
            UniteIngredient.Grammes => "g",
            UniteIngredient.Kilogrammes => "kg",
            UniteIngredient.Livres => "lbs",
            UniteIngredient.Onces => "oz",
            UniteIngredient.Millilitres => "ml",
            UniteIngredient.Litres => "L",
            UniteIngredient.CuillereSoupe => "c. à soupe",
            UniteIngredient.CuillereThe => "c. à thé",
            UniteIngredient.Pincee => "pincée",
            UniteIngredient.Unite => string.Empty,
            UniteIngredient.AuGout => "au goût",
            _ => string.Empty
        };
        return $"{qStr}{uStr}".Trim();
    }
}
