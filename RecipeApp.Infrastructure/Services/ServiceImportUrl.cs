using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using RecipeApp.Application.Common.Import;
using RecipeApp.Application.DTOs;
using RecipeApp.Application.Exceptions;
using RecipeApp.Application.Interfaces;

namespace RecipeApp.Infrastructure.Services;

/// <summary>
/// Importe une recette depuis une page web : d'abord les données structurées schema.org (gratuit et fidèle),
/// puis, à défaut, extraction du texte de la page par Gemini.
/// </summary>
public class ServiceImportUrl : IServiceImportUrl
{
    public const string NomClientPages = "ImportUrl.Pages";
    private const int TailleMaxOctets = 3_000_000;
    private const int LongueurMaxTexteIA = 30_000;

    private readonly IHttpClientFactory _fabriqueHttp;
    private readonly string _apiKey;
    private readonly string _modele;
    private readonly ILogger<ServiceImportUrl> _logger;

    public ServiceImportUrl(IHttpClientFactory fabriqueHttp, IConfiguration configuration, ILogger<ServiceImportUrl> logger)
    {
        _fabriqueHttp = fabriqueHttp;
        _apiKey = configuration["Gemini:ApiKey"] ?? throw new InvalidOperationException("Clé API Gemini manquante (Gemini:ApiKey).");
        _modele = configuration["Gemini:Model"] ?? "gemini-2.5-flash";
        _logger = logger;
    }

    public async Task<RecetteExtraiteDto> ImporterAsync(Uri url, CancellationToken annulation = default)
    {
        var html = await TelechargerPageAsync(url, annulation);

        var recette = AnalyseurJsonLdRecette.Extraire(html);
        if (recette is not null)
        {
            _logger.LogInformation("Recette importée depuis les données structurées de {Url}", url);
            return recette;
        }

        _logger.LogInformation("Pas de données structurées sur {Url} : repli sur Gemini", url);
        return await ExtraireAvecGeminiAsync(html, annulation);
    }

    private async Task<string> TelechargerPageAsync(Uri url, CancellationToken annulation)
    {
        var client = _fabriqueHttp.CreateClient(NomClientPages);
        using var requete = new HttpRequestMessage(HttpMethod.Get, url);
        requete.Headers.TryAddWithoutValidation("Accept", "text/html,application/xhtml+xml");
        requete.Headers.TryAddWithoutValidation("Accept-Language", "fr-CA,fr;q=0.9,en;q=0.8");
        requete.Headers.TryAddWithoutValidation("User-Agent", "Mozilla/5.0 (compatible; RecetteApp/1.0; +https://recetteapp.fly.dev)");

        HttpResponseMessage reponse;
        try
        {
            reponse = await client.SendAsync(requete, HttpCompletionOption.ResponseHeadersRead, annulation);
        }
        catch (HttpRequestException ex)
        {
            _logger.LogWarning(ex, "Page inaccessible : {Url}", url);
            throw new ImportUrlException("La page n'a pas pu être chargée. Vérifiez l'adresse.", ex);
        }
        catch (TaskCanceledException ex) when (!annulation.IsCancellationRequested)
        {
            throw new ImportUrlException("Le site a mis trop de temps à répondre.", ex);
        }

        using (reponse)
        {
            if (!reponse.IsSuccessStatusCode)
            {
                throw new ImportUrlException(reponse.StatusCode switch
                {
                    HttpStatusCode.NotFound => "Cette page est introuvable (404).",
                    HttpStatusCode.Forbidden or HttpStatusCode.Unauthorized => "Ce site refuse l'accès automatique à ses pages.",
                    _ => $"Le site a répondu avec une erreur ({(int)reponse.StatusCode})."
                });
            }

            var typeContenu = reponse.Content.Headers.ContentType?.MediaType ?? string.Empty;
            if (typeContenu.Length > 0 && !typeContenu.Contains("html", StringComparison.OrdinalIgnoreCase))
                throw new ImportUrlException("Ce lien ne mène pas à une page web.");

            await using var flux = await reponse.Content.ReadAsStreamAsync(annulation);
            using var memoire = new MemoryStream();
            var tampon = new byte[81920];
            int lus;
            while ((lus = await flux.ReadAsync(tampon, annulation)) > 0)
            {
                memoire.Write(tampon, 0, lus);
                if (memoire.Length > TailleMaxOctets)
                    break; // les données structurées sont presque toujours au début
            }

            var encodage = Encoding.UTF8;
            var jeu = reponse.Content.Headers.ContentType?.CharSet?.Trim('"');
            if (!string.IsNullOrEmpty(jeu))
            {
                try { encodage = Encoding.GetEncoding(jeu); }
                catch (ArgumentException) { }
            }

            return encodage.GetString(memoire.GetBuffer(), 0, (int)memoire.Length);
        }
    }

    private async Task<RecetteExtraiteDto> ExtraireAvecGeminiAsync(string html, CancellationToken annulation)
    {
        var texte = TexteDeLaPage(html);
        if (texte.Length < 200)
            throw new ImportUrlException("Aucune recette n'a été trouvée sur cette page.");

        var prompt = $$"""
            Voici le texte d'une page web. S'il contient une recette de cuisine, crée une fiche recette structurée en JSON.
            Ne reproduis pas mot pour mot le texte — formule la description et les étapes avec tes propres mots.
            S'il n'y a aucune recette, retourne {"titre": null, "ingredients": [], "etapes": []}.
            Retourne UNIQUEMENT un JSON valide avec ce format :
            {
              "titre": "nom de la recette",
              "description": "une courte description originale",
              "tempsPreparation": 30,
              "tempsCuisson": 20,
              "nombrePortions": 4,
              "difficulte": "Facile",
              "typeCuisine": "Française",
              "ingredients": [{"nom": "farine", "quantite": "250", "unite": "Grammes"}],
              "etapes": [{"numeroEtape": 1, "description": "..."}]
            }
            Valeurs possibles pour difficulte : Facile, Moyen, Difficile.
            Valeurs possibles pour unite : Tasse, Grammes, Kilogrammes, Millilitres, Litres, CuillereSoupe, CuillereThe, Livres, Onces, Pincee, Unite, AuGout.
            La quantité est toujours une chaîne contenant un nombre décimal (ex. "0.5").

            Texte de la page :
            {{texte}}
            """;

        var corps = new
        {
            contents = new[] { new { parts = new[] { new { text = prompt } } } },
            generationConfig = new { responseMimeType = "application/json", temperature = 0.2 }
        };

        var client = _fabriqueHttp.CreateClient(nameof(ServiceImportUrl));
        var urlApi = $"https://generativelanguage.googleapis.com/v1beta/models/{_modele}:generateContent?key={_apiKey}";
        using var requete = new HttpRequestMessage(HttpMethod.Post, urlApi)
        {
            Content = new StringContent(JsonSerializer.Serialize(corps), Encoding.UTF8, "application/json")
        };

        using var reponse = await client.SendAsync(requete, annulation);
        var contenu = await reponse.Content.ReadAsStringAsync(annulation);
        if (!reponse.IsSuccessStatusCode)
        {
            _logger.LogWarning("Import URL : Gemini en échec ({Statut}) : {Reponse}", (int)reponse.StatusCode, contenu);
            throw new ImportUrlException("L'analyse de la page a échoué. Réessayez plus tard.");
        }

        try
        {
            using var document = JsonDocument.Parse(contenu);
            var texteJson = document.RootElement
                .GetProperty("candidates")[0]
                .GetProperty("content")
                .GetProperty("parts")[0]
                .GetProperty("text")
                .GetString() ?? "{}";

            var recette = ServiceVision.ConvertirJsonRecette(texteJson);
            if (recette.Ingredients.Count == 0 && recette.Etapes.Count == 0)
                throw new ImportUrlException("Aucune recette n'a été trouvée sur cette page.");
            return recette;
        }
        catch (Exception ex) when (ex is JsonException or KeyNotFoundException or IndexOutOfRangeException or InvalidOperationException)
        {
            _logger.LogError(ex, "Import URL : réponse Gemini illisible : {Reponse}", contenu);
            throw new ImportUrlException("L'analyse de la page a échoué. Réessayez plus tard.", ex);
        }
    }

    /// <summary>Texte lisible de la page (sans scripts, styles ni balises), tronqué pour l'IA.</summary>
    public static string TexteDeLaPage(string html)
    {
        var sansCode = Regex.Replace(html, @"<(script|style|noscript|svg|nav|footer|header)\b[^>]*>.*?</\1>", " ",
            RegexOptions.IgnoreCase | RegexOptions.Singleline);
        var texte = AnalyseurJsonLdRecette.Nettoyer(sansCode);
        return texte.Length <= LongueurMaxTexteIA ? texte : texte[..LongueurMaxTexteIA];
    }
}
