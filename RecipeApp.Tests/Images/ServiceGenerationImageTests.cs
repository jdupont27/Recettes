using System.Net;
using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using RecipeApp.Application.Exceptions;
using RecipeApp.Infrastructure.Services;

namespace RecipeApp.Tests.Images;

public class ServiceGenerationImageTests
{
    private const string ReponseAvecImage = """
        {
          "candidates": [{
            "content": { "role": "model", "parts": [
              { "text": "Voici votre image.", "thought": true },
              { "inlineData": { "mimeType": "image/png", "data": "iVBORw0KGgo=" } }
            ]},
            "finishReason": "STOP"
          }]
        }
        """;

    [Fact]
    public async Task GenererImageRecetteAsync_RetourneLImageEtEnvoieLaCleEnEnTete()
    {
        var gestionnaire = new GestionnaireEnregistreur(HttpStatusCode.OK, ReponseAvecImage);
        var service = CreerService(gestionnaire, modeleImage: null);

        var image = await service.GenererImageRecetteAsync("Tarte aux pommes", null, new[] { "pommes" });

        Assert.Equal("iVBORw0KGgo=", image.Base64);
        Assert.Equal("image/png", image.TypeMime);

        var requete = gestionnaire.DerniereRequete!;
        Assert.Contains(ServiceGenerationImage.ModeleParDefaut, requete.RequestUri!.ToString(), StringComparison.Ordinal);
        Assert.DoesNotContain("cle-test", requete.RequestUri!.ToString(), StringComparison.Ordinal);
        Assert.Equal("cle-test", requete.Headers.GetValues("x-goog-api-key").Single());
        Assert.Contains("\"IMAGE\"", gestionnaire.DernierCorps, StringComparison.Ordinal);
        Assert.Contains("Tarte aux pommes", gestionnaire.DernierCorps, StringComparison.Ordinal);
    }

    [Fact]
    public async Task GenererImageRecetteAsync_UtiliseLeModeleConfigure()
    {
        var gestionnaire = new GestionnaireEnregistreur(HttpStatusCode.OK, ReponseAvecImage);
        var service = CreerService(gestionnaire, modeleImage: "gemini-3.1-flash-image");

        await service.GenererImageRecetteAsync("Soupe", null, Array.Empty<string>());

        Assert.Contains("models/gemini-3.1-flash-image:generateContent", gestionnaire.DerniereRequete!.RequestUri!.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task GenererImageRecetteAsync_QuandLeQuotaEstAtteint_LanceUneErreurLisible()
    {
        var service = CreerService(new GestionnaireEnregistreur(HttpStatusCode.TooManyRequests, "{}"), modeleImage: null);

        var ex = await Assert.ThrowsAsync<GenerationImageException>(
            () => service.GenererImageRecetteAsync("Soupe", null, Array.Empty<string>()));

        Assert.Contains("limite", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task GenererImageRecetteAsync_QuandAucuneImageNEstRetournee_LanceUneErreurLisible()
    {
        const string sansImage = """{ "candidates": [{ "content": { "parts": [{ "text": "Désolé." }] }, "finishReason": "STOP" }] }""";
        var service = CreerService(new GestionnaireEnregistreur(HttpStatusCode.OK, sansImage), modeleImage: null);

        await Assert.ThrowsAsync<GenerationImageException>(
            () => service.GenererImageRecetteAsync("Soupe", null, Array.Empty<string>()));
    }

    [Fact]
    public void ConstruirePrompt_InclutTitreIngredientsEtInterditLeTexte()
    {
        var prompt = ServiceGenerationImage.ConstruirePrompt("Pâté chinois", "Un classique québécois.", new[] { "boeuf", "maïs", "pommes de terre" });

        Assert.Contains("« Pâté chinois »", prompt, StringComparison.Ordinal);
        Assert.Contains("Un classique québécois.", prompt, StringComparison.Ordinal);
        Assert.Contains("boeuf, maïs, pommes de terre", prompt, StringComparison.Ordinal);
        Assert.Contains("Aucun texte", prompt, StringComparison.Ordinal);
    }

    private static ServiceGenerationImage CreerService(HttpMessageHandler gestionnaire, string? modeleImage)
    {
        var valeurs = new Dictionary<string, string?> { ["Gemini:ApiKey"] = "cle-test", ["Gemini:ImageModel"] = modeleImage };
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(valeurs).Build();
        return new ServiceGenerationImage(new HttpClient(gestionnaire), configuration, NullLogger<ServiceGenerationImage>.Instance);
    }

    private sealed class GestionnaireEnregistreur : HttpMessageHandler
    {
        private readonly HttpStatusCode _code;
        private readonly string _contenu;

        public HttpRequestMessage? DerniereRequete { get; private set; }
        public string DernierCorps { get; private set; } = string.Empty;

        public GestionnaireEnregistreur(HttpStatusCode code, string contenu)
        {
            _code = code;
            _contenu = contenu;
        }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            DerniereRequete = request;
            DernierCorps = request.Content == null ? string.Empty : await request.Content.ReadAsStringAsync(cancellationToken);
            return new HttpResponseMessage(_code) { Content = new StringContent(_contenu, Encoding.UTF8, "application/json") };
        }
    }
}
