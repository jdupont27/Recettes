using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Xml;
using RecipeApp.Application.DTOs;

namespace RecipeApp.Application.Common.Import;

/// <summary>
/// Lit les données structurées schema.org/Recipe (JSON-LD) qu'exposent la plupart des sites de recettes.
/// Aucun appel à l'IA : gratuit, rapide et fidèle aux données du site.
/// </summary>
public static partial class AnalyseurJsonLdRecette
{
    [GeneratedRegex(@"<script[^>]*type\s*=\s*[""']application/ld\+json[""'][^>]*>(?<json>.*?)</script>", RegexOptions.IgnoreCase | RegexOptions.Singleline)]
    private static partial Regex RegexScriptJsonLd();

    [GeneratedRegex(@"<[^>]+>")]
    private static partial Regex RegexBalises();

    [GeneratedRegex(@"\d+")]
    private static partial Regex RegexNombre();

    /// <summary>Retourne la recette trouvée dans la page, ou <c>null</c> si la page n'en déclare pas.</summary>
    public static RecetteExtraiteDto? Extraire(string html)
    {
        foreach (Match script in RegexScriptJsonLd().Matches(html))
        {
            JsonDocument document;
            try
            {
                document = JsonDocument.Parse(script.Groups["json"].Value, new JsonDocumentOptions
                {
                    AllowTrailingCommas = true,
                    CommentHandling = JsonCommentHandling.Skip
                });
            }
            catch (JsonException)
            {
                continue;
            }

            using (document)
            {
                var recette = TrouverRecette(document.RootElement, profondeur: 0);
                if (recette is { } element)
                {
                    var resultat = Convertir(element);
                    if (resultat.Ingredients.Count > 0 || resultat.Etapes.Count > 0)
                        return resultat;
                }
            }
        }

        return null;
    }

    private static JsonElement? TrouverRecette(JsonElement element, int profondeur)
    {
        if (profondeur > 6)
            return null;

        switch (element.ValueKind)
        {
            case JsonValueKind.Array:
                foreach (var enfant in element.EnumerateArray())
                    if (TrouverRecette(enfant, profondeur + 1) is { } trouve)
                        return trouve;
                break;

            case JsonValueKind.Object:
                if (EstDeType(element, "Recipe"))
                    return element;
                foreach (var propriete in element.EnumerateObject())
                {
                    if (propriete.Value.ValueKind is JsonValueKind.Object or JsonValueKind.Array
                        && TrouverRecette(propriete.Value, profondeur + 1) is { } trouve)
                        return trouve;
                }
                break;
        }

        return null;
    }

    private static bool EstDeType(JsonElement objet, string type)
    {
        if (!objet.TryGetProperty("@type", out var valeur))
            return false;
        return valeur.ValueKind switch
        {
            JsonValueKind.String => string.Equals(valeur.GetString(), type, StringComparison.OrdinalIgnoreCase),
            JsonValueKind.Array => valeur.EnumerateArray().Any(v =>
                v.ValueKind == JsonValueKind.String && string.Equals(v.GetString(), type, StringComparison.OrdinalIgnoreCase)),
            _ => false
        };
    }

    private static RecetteExtraiteDto Convertir(JsonElement recette)
    {
        var preparation = Minutes(Texte(recette, "prepTime"));
        var cuisson = Minutes(Texte(recette, "cookTime"));
        var total = Minutes(Texte(recette, "totalTime"));
        if (cuisson == 0 && total > preparation)
            cuisson = total - preparation;

        var lignesIngredients = Lignes(recette, "recipeIngredient");
        if (lignesIngredients.Count == 0)
            lignesIngredients = Lignes(recette, "ingredients");

        var etapes = new List<string>();
        if (recette.TryGetProperty("recipeInstructions", out var instructions))
            AjouterEtapes(instructions, etapes, 0);

        return new RecetteExtraiteDto
        {
            Titre = Tronquer(Nettoyer(Texte(recette, "name")), 200),
            Description = NullSiVide(Tronquer(Nettoyer(Texte(recette, "description")), 1500)),
            TempsPreparation = preparation,
            TempsCuisson = cuisson,
            NombrePortions = Portions(recette),
            TypeCuisine = NullSiVide(Tronquer(Nettoyer(Texte(recette, "recipeCuisine")), 100)),
            Ingredients = lignesIngredients
                .Select(Nettoyer)
                .Where(l => l.Length > 0)
                .Select((ligne, i) => AnalyseurLigneIngredient.Analyser(ligne, i + 1))
                .Where(i => i.Nom.Length > 0)
                .ToList(),
            Etapes = etapes
                .Select((texte, i) => new EtapeDto { Id = Guid.NewGuid(), NumeroEtape = i + 1, Description = Tronquer(texte, 2000) })
                .ToList()
        };
    }

    private static void AjouterEtapes(JsonElement valeur, List<string> etapes, int profondeur)
    {
        if (profondeur > 4) return;

        switch (valeur.ValueKind)
        {
            case JsonValueKind.String:
                // Parfois une seule chaîne avec des retours à la ligne ou des balises
                var texte = valeur.GetString() ?? string.Empty;
                texte = Regex.Replace(texte, @"<\s*(?:br|/p|/li)\s*/?>", "\n", RegexOptions.IgnoreCase);
                foreach (var ligne in texte.Split('\n'))
                {
                    var propre = Nettoyer(ligne);
                    if (propre.Length > 0) etapes.Add(propre);
                }
                break;

            case JsonValueKind.Array:
                foreach (var enfant in valeur.EnumerateArray())
                    AjouterEtapes(enfant, etapes, profondeur + 1);
                break;

            case JsonValueKind.Object:
                // HowToSection : liste d'étapes imbriquées
                if (valeur.TryGetProperty("itemListElement", out var elements))
                {
                    AjouterEtapes(elements, etapes, profondeur + 1);
                }
                else
                {
                    var etape = Nettoyer(Texte(valeur, "text"));
                    if (etape.Length == 0) etape = Nettoyer(Texte(valeur, "name"));
                    if (etape.Length > 0) etapes.Add(etape);
                }
                break;
        }
    }

    private static int Portions(JsonElement recette)
    {
        if (!recette.TryGetProperty("recipeYield", out var rendement))
            return 4;

        List<JsonElement> candidats = rendement.ValueKind == JsonValueKind.Array
            ? rendement.EnumerateArray().ToList()
            : [rendement];

        foreach (var candidat in candidats)
        {
            if (candidat.ValueKind == JsonValueKind.Number && candidat.TryGetInt32(out var nombre) && nombre is > 0 and < 100)
                return nombre;
            if (candidat.ValueKind == JsonValueKind.String
                && RegexNombre().Match(candidat.GetString() ?? string.Empty) is { Success: true } m
                && int.TryParse(m.Value, out var lu) && lu is > 0 and < 100)
                return lu;
        }

        return 4;
    }

    private static int Minutes(string? dureeIso)
    {
        if (string.IsNullOrWhiteSpace(dureeIso))
            return 0;
        try
        {
            var duree = XmlConvert.ToTimeSpan(dureeIso.Trim());
            return duree > TimeSpan.Zero && duree < TimeSpan.FromDays(3) ? (int)Math.Round(duree.TotalMinutes) : 0;
        }
        catch (FormatException)
        {
            return 0;
        }
    }

    private static string? Texte(JsonElement objet, string propriete)
    {
        if (!objet.TryGetProperty(propriete, out var valeur))
            return null;
        return valeur.ValueKind switch
        {
            JsonValueKind.String => valeur.GetString(),
            JsonValueKind.Number => valeur.GetRawText(),
            JsonValueKind.Array => valeur.EnumerateArray().Where(v => v.ValueKind == JsonValueKind.String).Select(v => v.GetString()).FirstOrDefault(),
            _ => null
        };
    }

    private static List<string> Lignes(JsonElement objet, string propriete)
    {
        if (!objet.TryGetProperty(propriete, out var valeur))
            return [];
        return valeur.ValueKind switch
        {
            JsonValueKind.Array => valeur.EnumerateArray().Where(v => v.ValueKind == JsonValueKind.String).Select(v => v.GetString() ?? string.Empty).ToList(),
            JsonValueKind.String => [valeur.GetString() ?? string.Empty],
            _ => []
        };
    }

    /// <summary>Retire les balises HTML, décode les entités et normalise les espaces.</summary>
    public static string Nettoyer(string? texte)
    {
        if (string.IsNullOrWhiteSpace(texte)) return string.Empty;
        var sansBalises = RegexBalises().Replace(texte, " ");
        var decode = WebUtility.HtmlDecode(WebUtility.HtmlDecode(sansBalises));
        var compact = Regex.Replace(decode, @"\s+", " ");
        // Les balises remplacées par des espaces laissent parfois « mot . » : on recolle la ponctuation
        return Regex.Replace(compact, @"\s+([.,])", "$1").Trim();
    }

    private static string Tronquer(string texte, int longueur) => texte.Length <= longueur ? texte : texte[..longueur];

    private static string? NullSiVide(string texte) => string.IsNullOrWhiteSpace(texte) ? null : texte;
}
