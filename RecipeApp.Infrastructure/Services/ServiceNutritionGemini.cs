using System.Globalization;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using RecipeApp.Application.DTOs;
using RecipeApp.Application.Interfaces;
using RecipeApp.Domain.Enums;

namespace RecipeApp.Infrastructure.Services;

/// <summary>Estime la valeur nutritive d'une recette (par portion) avec l'API Gemini.</summary>
public class ServiceNutritionGemini : IServiceNutrition
{
    private static readonly JsonSerializerOptions OptionsJson = new() { PropertyNameCaseInsensitive = true };

    private readonly HttpClient _httpClient;
    private readonly string _apiKey;
    private readonly string _modele;
    private readonly ILogger<ServiceNutritionGemini> _logger;

    public ServiceNutritionGemini(HttpClient httpClient, IConfiguration configuration, ILogger<ServiceNutritionGemini> logger)
    {
        _httpClient = httpClient;
        _apiKey = configuration["Gemini:ApiKey"] ?? throw new InvalidOperationException("Clé API Gemini manquante (Gemini:ApiKey).");
        _modele = configuration["Gemini:Model"] ?? "gemini-2.5-flash";
        _logger = logger;
    }

    public async Task<ValeurNutritiveDto?> EstimerAsync(
        string titre,
        int nombrePortions,
        IReadOnlyList<IngredientDto> ingredients,
        CancellationToken annulation = default)
    {
        var prompt = ConstruirePrompt(titre, nombrePortions, ingredients);

        var corps = new
        {
            contents = new[] { new { parts = new[] { new { text = prompt } } } },
            generationConfig = new
            {
                // Sortie JSON garantie (pas de balises markdown) et réponses plus stables
                responseMimeType = "application/json",
                temperature = 0.2
            }
        };

        var url = $"https://generativelanguage.googleapis.com/v1beta/models/{_modele}:generateContent?key={_apiKey}";
        using var requete = new HttpRequestMessage(HttpMethod.Post, url);
        requete.Content = new StringContent(JsonSerializer.Serialize(corps), Encoding.UTF8, "application/json");

        string contenu;
        try
        {
            var reponse = await _httpClient.SendAsync(requete, annulation);
            contenu = await reponse.Content.ReadAsStringAsync(annulation);
            if (!reponse.IsSuccessStatusCode)
            {
                _logger.LogWarning("Estimation nutritive Gemini en échec ({Statut}) : {Reponse}", (int)reponse.StatusCode, contenu);
                return null;
            }
        }
        catch (HttpRequestException ex)
        {
            _logger.LogWarning(ex, "Appel Gemini impossible pour l'estimation nutritive.");
            return null;
        }
        catch (TaskCanceledException ex) when (!annulation.IsCancellationRequested)
        {
            _logger.LogWarning(ex, "Délai dépassé lors de l'estimation nutritive Gemini.");
            return null;
        }

        try
        {
            var reponseApi = JsonSerializer.Deserialize<ReponseGemini>(contenu, OptionsJson);
            var candidat = reponseApi?.Candidates?.FirstOrDefault();
            var texte = candidat?.Content?.Parts?.FirstOrDefault()?.Text;
            if (string.IsNullOrWhiteSpace(texte))
            {
                _logger.LogWarning("Gemini n'a pas produit d'estimation nutritive. finishReason={Raison}", candidat?.FinishReason ?? "inconnu");
                return null;
            }

            var resultat = Interpreter(texte);
            if (resultat is null)
                return null;

            resultat.Modele = _modele;
            return resultat;
        }
        catch (JsonException ex)
        {
            _logger.LogError(ex, "Réponse Gemini (nutrition) illisible : {Reponse}", contenu);
            return null;
        }
    }

    public static string ConstruirePrompt(string titre, int nombrePortions, IReadOnlyList<IngredientDto> ingredients)
    {
        var liste = new StringBuilder();
        foreach (var ingredient in ingredients.OrderBy(i => i.Ordre))
            liste.Append("- ").Append(FormaterIngredient(ingredient)).Append('\n');

        return $$"""
            Tu es un nutritionniste. Estime la valeur nutritive de la recette ci-dessous, PAR PORTION,
            en te basant sur des données de référence (Fichier canadien sur les éléments nutritifs / USDA).

            Recette : {{titre}}
            Nombre de portions : {{nombrePortions}}
            Ingrédients (pour la recette complète) :
            {{liste}}
            Règles :
            - Calcule le total de la recette, puis divise par le nombre de portions.
            - Pour un ingrédient « au goût » ou sans quantité, utilise une quantité typique raisonnable.
            - Considère les ingrédients crus/tels qu'achetés, sauf indication contraire.
            - Utilise null si une valeur ne peut vraiment pas être estimée.
            - "remarques" : une ou deux phrases courtes en français sur les hypothèses importantes (ou null).

            Retourne UNIQUEMENT un objet JSON avec exactement ces clés (nombres, sans unités) :
            {
              "portionGrammes": 0,
              "calories": 0,
              "lipides": 0,
              "lipidesSatures": 0,
              "lipidesTrans": 0,
              "cholesterol": 0,
              "sodium": 0,
              "glucides": 0,
              "fibres": 0,
              "sucres": 0,
              "proteines": 0,
              "potassium": 0,
              "calcium": 0,
              "fer": 0,
              "vitamineA": 0,
              "vitamineC": 0,
              "vitamineD": 0,
              "magnesium": 0,
              "remarques": null
            }
            Unités : portionGrammes en g; calories en kcal; lipides, lipidesSatures, lipidesTrans, glucides,
            fibres, sucres, proteines en g; cholesterol, sodium, potassium, calcium, fer, vitamineC, magnesium en mg;
            vitamineA et vitamineD en µg.
            """;
    }

    /// <summary>Convertit le JSON produit par Gemini en DTO, ou null s'il est inutilisable.</summary>
    public static ValeurNutritiveDto? Interpreter(string texteJson)
    {
        var texte = texteJson.Trim();
        if (texte.StartsWith("```"))
            texte = string.Join('\n', texte.Split('\n').Skip(1).SkipLast(1));

        using var document = JsonDocument.Parse(texte);
        var racine = document.RootElement;
        if (racine.ValueKind == JsonValueKind.Array && racine.GetArrayLength() > 0)
            racine = racine[0];
        if (racine.ValueKind != JsonValueKind.Object)
            return null;

        var resultat = new ValeurNutritiveDto
        {
            PortionGrammes = LireNombre(racine, "portionGrammes"),
            Calories = LireNombre(racine, "calories"),
            Lipides = LireNombre(racine, "lipides"),
            LipidesSatures = LireNombre(racine, "lipidesSatures"),
            LipidesTrans = LireNombre(racine, "lipidesTrans"),
            Cholesterol = LireNombre(racine, "cholesterol"),
            Sodium = LireNombre(racine, "sodium"),
            Glucides = LireNombre(racine, "glucides"),
            Fibres = LireNombre(racine, "fibres"),
            Sucres = LireNombre(racine, "sucres"),
            Proteines = LireNombre(racine, "proteines"),
            Potassium = LireNombre(racine, "potassium"),
            Calcium = LireNombre(racine, "calcium"),
            Fer = LireNombre(racine, "fer"),
            VitamineA = LireNombre(racine, "vitamineA"),
            VitamineC = LireNombre(racine, "vitamineC"),
            VitamineD = LireNombre(racine, "vitamineD"),
            Magnesium = LireNombre(racine, "magnesium"),
            Remarques = LireTexte(racine, "remarques", 1000)
        };

        // Sans calories ni macronutriments, l'estimation n'a pas de valeur : on ne la met pas en cache
        if (resultat.Calories is null && resultat.Proteines is null && resultat.Glucides is null && resultat.Lipides is null)
            return null;

        return resultat;
    }

    private static decimal? LireNombre(JsonElement objet, string nom)
    {
        if (!TrouverPropriete(objet, nom, out var valeur))
            return null;

        decimal? nombre = valeur.ValueKind switch
        {
            JsonValueKind.Number when valeur.TryGetDecimal(out var d) => d,
            JsonValueKind.String when decimal.TryParse(
                valeur.GetString()?.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out var d) => d,
            _ => null
        };

        // Valeurs négatives ou absurdes rejetées; arrondi au centième (précision de la colonne)
        if (nombre is null || nombre < 0 || nombre > 99_999_999m)
            return null;
        return Math.Round(nombre.Value, 2, MidpointRounding.AwayFromZero);
    }

    private static string? LireTexte(JsonElement objet, string nom, int longueurMax)
    {
        if (!TrouverPropriete(objet, nom, out var valeur) || valeur.ValueKind != JsonValueKind.String)
            return null;
        var texte = valeur.GetString()?.Trim();
        if (string.IsNullOrEmpty(texte))
            return null;
        return texte.Length <= longueurMax ? texte : texte[..longueurMax];
    }

    private static bool TrouverPropriete(JsonElement objet, string nom, out JsonElement valeur)
    {
        foreach (var propriete in objet.EnumerateObject())
        {
            if (string.Equals(propriete.Name, nom, StringComparison.OrdinalIgnoreCase))
            {
                valeur = propriete.Value;
                return true;
            }
        }
        valeur = default;
        return false;
    }

    private static string FormaterIngredient(IngredientDto ingredient)
    {
        if (ingredient.Unite == UniteIngredient.AuGout)
            return $"{ingredient.Nom} (au goût)";

        var unite = ingredient.Unite switch
        {
            UniteIngredient.Tasse => "tasse(s)",
            UniteIngredient.Grammes => "g",
            UniteIngredient.Kilogrammes => "kg",
            UniteIngredient.Millilitres => "ml",
            UniteIngredient.Litres => "L",
            UniteIngredient.CuillereSoupe => "c. à soupe",
            UniteIngredient.CuillereThe => "c. à thé",
            UniteIngredient.Livres => "lb",
            UniteIngredient.Onces => "oz",
            UniteIngredient.Pincee => "pincée(s)",
            _ => string.Empty
        };

        if (ingredient.Quantite <= 0)
            return $"{ingredient.Nom} (quantité non précisée)";

        var quantite = ingredient.Quantite.ToString("0.###", CultureInfo.InvariantCulture);
        return string.IsNullOrEmpty(unite)
            ? $"{quantite} × {ingredient.Nom}"
            : $"{quantite} {unite} {ingredient.Nom}";
    }

    // Désérialisation de la réponse Gemini
    private class ReponseGemini { public List<CandidatGemini>? Candidates { get; set; } }
    private class CandidatGemini { public ContenuGemini? Content { get; set; } public string? FinishReason { get; set; } }
    private class ContenuGemini { public List<PartieGemini>? Parts { get; set; } }
    private class PartieGemini { public string? Text { get; set; } }
}
