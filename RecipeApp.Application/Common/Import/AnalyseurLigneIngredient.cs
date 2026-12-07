using System.Globalization;
using System.Text.RegularExpressions;
using RecipeApp.Application.DTOs;
using RecipeApp.Domain.Enums;

namespace RecipeApp.Application.Common.Import;

/// <summary>
/// Transforme une ligne d'ingrédient en texte libre (« 1 ½ tasse de farine », « 2 tbsp butter »)
/// en quantité, unité et nom.
/// </summary>
public static partial class AnalyseurLigneIngredient
{
    // Unités reconnues, les plus longues d'abord pour éviter les correspondances partielles
    private static readonly (string Motif, UniteIngredient Unite)[] Unites =
    [
        (@"cuill[eè]res?\s+[àa]\s+soupe", UniteIngredient.CuillereSoupe),
        (@"cuill[eè]res?\s+[àa]\s+(?:th[ée]|caf[ée])", UniteIngredient.CuillereThe),
        (@"c\.?\s*[àa]\.?\s*soupe", UniteIngredient.CuillereSoupe),
        (@"c\.?\s*[àa]\.?\s*(?:th[ée]|caf[ée])", UniteIngredient.CuillereThe),
        (@"c\.\s*[àa]\.?\s*s\.?", UniteIngredient.CuillereSoupe),
        (@"c\.\s*[àa]\.?\s*[tc]\.?", UniteIngredient.CuillereThe),
        (@"tablespoons?|tbsps?|tbs|cs", UniteIngredient.CuillereSoupe),
        (@"teaspoons?|tsps?|ct", UniteIngredient.CuillereThe),
        (@"tasses?|cups?", UniteIngredient.Tasse),
        (@"kilogrammes?|kilos?|kg", UniteIngredient.Kilogrammes),
        (@"grammes?|grams?|gr|g", UniteIngredient.Grammes),
        (@"millilitres?|milliliters?|ml", UniteIngredient.Millilitres),
        (@"litres?|liters?|l", UniteIngredient.Litres),
        (@"livres?|pounds?|lbs?", UniteIngredient.Livres),
        (@"onces?|ounces?|oz", UniteIngredient.Onces),
        (@"pinc[ée]es?|pinch(?:es)?", UniteIngredient.Pincee)
    ];

    private static readonly Regex RegexUnite = new(
        @"^\s*(?:" + string.Join("|", Unites.Select((u, i) => $"(?<u{i}>{u.Motif})")) + @")(?![\p{L}])\.?\s*",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    [GeneratedRegex(@"^\s*(?<q>\d+\s+\d+/\d+|\d+/\d+|\d+(?:[.,]\d+)?)(?:\s*(?:-|–|à|to)\s*\d+(?:[.,]\d+)?(?:/\d+)?)?\s*", RegexOptions.IgnoreCase)]
    private static partial Regex RegexQuantite();

    [GeneratedRegex(@"\s*,?\s*\(?\b(?:au go[uû]t|to taste|facultatif|optionnel|optional)\b\)?", RegexOptions.IgnoreCase)]
    private static partial Regex RegexAuGout();

    [GeneratedRegex(@"^(?:\([^)]*\)\s*)?(?:de\s+|d['’]\s*|of\s+)?", RegexOptions.IgnoreCase)]
    private static partial Regex RegexPreposition();

    private static readonly Dictionary<char, string> FractionsUnicode = new()
    {
        ['¼'] = " 1/4", ['½'] = " 1/2", ['¾'] = " 3/4", ['⅓'] = " 1/3", ['⅔'] = " 2/3",
        ['⅛'] = " 1/8", ['⅜'] = " 3/8", ['⅝'] = " 5/8", ['⅞'] = " 7/8", ['⅕'] = " 1/5"
    };

    public static IngredientDto Analyser(string ligne, int ordre = 0)
    {
        var texte = NormaliserFractions(ligne ?? string.Empty).Trim();

        var auGout = RegexAuGout().IsMatch(texte);
        if (auGout)
            texte = RegexAuGout().Replace(texte, string.Empty).Trim();

        decimal quantite = 0;
        var correspondanceQuantite = RegexQuantite().Match(texte);
        if (correspondanceQuantite.Success)
        {
            quantite = LireQuantite(correspondanceQuantite.Groups["q"].Value);
            texte = texte[correspondanceQuantite.Length..];
        }

        var unite = UniteIngredient.Unite;
        if (correspondanceQuantite.Success)
        {
            var correspondanceUnite = RegexUnite.Match(texte);
            if (correspondanceUnite.Success)
            {
                for (var i = 0; i < Unites.Length; i++)
                {
                    if (correspondanceUnite.Groups[$"u{i}"].Success)
                    {
                        unite = Unites[i].Unite;
                        break;
                    }
                }
                texte = texte[correspondanceUnite.Length..];
            }
        }

        var nom = RegexPreposition().Replace(texte.Trim(), string.Empty).Trim().TrimEnd(',', ';').Trim();
        if (nom.Length > 200)
            nom = nom[..200];

        if (quantite <= 0 && auGout)
            unite = UniteIngredient.AuGout;

        return new IngredientDto
        {
            Id = Guid.NewGuid(),
            Nom = nom,
            Quantite = quantite,
            Unite = unite,
            Ordre = ordre
        };
    }

    private static string NormaliserFractions(string texte)
    {
        foreach (var (glyphe, remplacement) in FractionsUnicode)
            texte = texte.Replace(glyphe.ToString(), remplacement);
        // « 1 1/2 » peut maintenant contenir deux espaces
        return Regex.Replace(texte, @"\s{2,}", " ");
    }

    private static decimal LireQuantite(string valeur)
    {
        decimal total = 0;
        foreach (var partie in valeur.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            if (partie.Contains('/'))
            {
                var morceaux = partie.Split('/');
                if (decimal.TryParse(morceaux[0], NumberStyles.Number, CultureInfo.InvariantCulture, out var numerateur)
                    && decimal.TryParse(morceaux[1], NumberStyles.Number, CultureInfo.InvariantCulture, out var denominateur)
                    && denominateur != 0)
                    total += numerateur / denominateur;
            }
            else if (decimal.TryParse(partie.Replace(',', '.'), NumberStyles.Number, CultureInfo.InvariantCulture, out var nombre))
            {
                total += nombre;
            }
        }
        return Math.Round(total, 3);
    }
}
