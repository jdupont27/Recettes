using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using RecipeApp.Application.DTOs;
using RecipeApp.Application.Exceptions;
using RecipeApp.Application.Interfaces;

namespace RecipeApp.Infrastructure.Services;

/// <summary>
/// Génère une image générique de la recette avec un modèle d'image Gemini (« Nano Banana »).
/// Le modèle par défaut est le moins cher (Nano Banana 2 Lite) ; il se change avec Gemini:ImageModel.
/// </summary>
public class ServiceGenerationImage : IServiceGenerationImage
{
    public const string ModeleParDefaut = "gemini-3.1-flash-lite-image";
    private const int LongueurMaxDescription = 300;

    private readonly HttpClient _httpClient;
    private readonly string _apiKey;
    private readonly string _modele;
    private readonly ILogger<ServiceGenerationImage> _logger;

    private static readonly JsonSerializerOptions OptionsJson = new() { PropertyNameCaseInsensitive = true };

    public ServiceGenerationImage(HttpClient httpClient, IConfiguration configuration, ILogger<ServiceGenerationImage> logger)
    {
        _httpClient = httpClient;
        _apiKey = configuration["Gemini:ApiKey"] ?? throw new InvalidOperationException("Clé API Gemini manquante (Gemini:ApiKey).");
        var modele = configuration["Gemini:ImageModel"];
        _modele = string.IsNullOrWhiteSpace(modele) ? ModeleParDefaut : modele;
        _logger = logger;
    }

    public async Task<ImageGenereeDto> GenererImageRecetteAsync(
        string titre,
        string? description,
        IReadOnlyList<string> ingredients,
        CancellationToken annulation = default)
    {
        var corps = new
        {
            contents = new[]
            {
                new { parts = new[] { new { text = ConstruirePrompt(titre, description, ingredients) } } }
            },
            generationConfig = new
            {
                responseModalities = new[] { "TEXT", "IMAGE" },
                imageConfig = new { aspectRatio = "4:3" }
            }
        };

        // Clé passée en en-tête (et non dans l'URL) pour qu'elle n'apparaisse pas dans les journaux.
        var url = $"https://generativelanguage.googleapis.com/v1beta/models/{_modele}:generateContent";
        using var requete = new HttpRequestMessage(HttpMethod.Post, url);
        requete.Headers.Add("x-goog-api-key", _apiKey);
        requete.Content = new StringContent(JsonSerializer.Serialize(corps), Encoding.UTF8, "application/json");

        HttpResponseMessage reponse;
        try
        {
            reponse = await _httpClient.SendAsync(requete, annulation);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException && !annulation.IsCancellationRequested)
        {
            _logger.LogError(ex, "Appel à Gemini (génération d'image) impossible.");
            throw new GenerationImageException("Le service de génération d'image ne répond pas. Réessayez dans un moment.");
        }

        using (reponse)
        {
            var contenu = await reponse.Content.ReadAsStringAsync(annulation);

            if (!reponse.IsSuccessStatusCode)
            {
                _logger.LogError("Gemini (génération d'image, modèle {Modele}) a répondu {Code} : {Reponse}",
                    _modele, (int)reponse.StatusCode, contenu);

                throw new GenerationImageException(reponse.StatusCode == HttpStatusCode.TooManyRequests
                    ? "La limite de génération d'images est atteinte pour l'instant. Réessayez plus tard."
                    : "La génération de l'image a échoué. Réessayez dans un moment.");
            }

            ReponseGemini? reponseApi;
            try
            {
                reponseApi = JsonSerializer.Deserialize<ReponseGemini>(contenu, OptionsJson);
            }
            catch (JsonException ex)
            {
                _logger.LogError(ex, "Réponse Gemini illisible (génération d'image).");
                throw new GenerationImageException("La génération de l'image a échoué. Réessayez dans un moment.");
            }

            var candidat = reponseApi?.Candidates?.FirstOrDefault();
            var image = candidat?.Content?.Parts?
                .FirstOrDefault(p => p.Thought != true && !string.IsNullOrEmpty(p.InlineData?.Data))
                ?.InlineData;

            if (image == null)
            {
                _logger.LogWarning("Gemini n'a pas retourné d'image. finishReason={Raison}, blockReason={Blocage}",
                    candidat?.FinishReason ?? "inconnu", reponseApi?.PromptFeedback?.BlockReason ?? "aucun");
                throw new GenerationImageException(
                    "L'IA n'a pas pu créer d'image pour cette recette. Essayez de préciser le titre, puis réessayez.");
            }

            var typeMime = string.IsNullOrWhiteSpace(image.MimeType) ? "image/png" : image.MimeType;
            _logger.LogInformation("Image de recette générée ({TypeMime}, modèle {Modele}).", typeMime, _modele);

            return new ImageGenereeDto { Base64 = image.Data!, TypeMime = typeMime };
        }
    }

    /// <summary>Construit la consigne envoyée au modèle : une photo culinaire générique, sans texte.</summary>
    public static string ConstruirePrompt(string titre, string? description, IReadOnlyList<string> ingredients)
    {
        var prompt = new StringBuilder();
        prompt.Append("Photographie culinaire réaliste et appétissante du plat suivant : « ").Append(titre).Append(" ».");

        if (!string.IsNullOrWhiteSpace(description))
        {
            var desc = description.Length > LongueurMaxDescription
                ? description[..LongueurMaxDescription] + "…"
                : description;
            prompt.Append(" Description : ").Append(desc);
        }

        if (ingredients.Count > 0)
            prompt.Append(" Ingrédients principaux : ").Append(string.Join(", ", ingredients)).Append('.');

        prompt.Append(" Le plat terminé est servi joliment dans une assiette ou un plat adapté, sur une table de cuisine,")
              .Append(" lumière naturelle douce, vue de trois-quarts, arrière-plan sobre et légèrement flou.")
              .Append(" Aucun texte, aucune lettre, aucun logo, aucun filigrane, aucune personne.");

        return prompt.ToString();
    }

    // Désérialisation de la réponse Gemini
    private class ReponseGemini
    {
        public List<CandidatGemini>? Candidates { get; set; }
        public RetourPrompt? PromptFeedback { get; set; }
    }
    private class RetourPrompt { public string? BlockReason { get; set; } }
    private class CandidatGemini { public ContenuGemini? Content { get; set; } public string? FinishReason { get; set; } }
    private class ContenuGemini { public List<PartieGemini>? Parts { get; set; } }
    private class PartieGemini
    {
        public string? Text { get; set; }
        public bool? Thought { get; set; }
        public DonneesInline? InlineData { get; set; }
    }
    private class DonneesInline { public string? MimeType { get; set; } public string? Data { get; set; } }
}
