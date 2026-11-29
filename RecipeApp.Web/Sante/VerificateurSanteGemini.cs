using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace RecipeApp.Web.Sante;

/// <summary>
/// Vérifie que l'API Gemini est joignable via un GET léger sur les métadonnées du modèle
/// (pas un appel generateContent, pour rester rapide et peu coûteux).
/// </summary>
public sealed class VerificateurSanteGemini : IHealthCheck
{
    public const string NomClientHttp = nameof(VerificateurSanteGemini);
    private static readonly TimeSpan DelaiMaximum = TimeSpan.FromSeconds(3);

    private readonly IHttpClientFactory _fabriqueHttp;
    private readonly IConfiguration _configuration;

    public VerificateurSanteGemini(IHttpClientFactory fabriqueHttp, IConfiguration configuration)
    {
        _fabriqueHttp = fabriqueHttp;
        _configuration = configuration;
    }

    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        var cleApi = _configuration["Gemini:ApiKey"];
        var modele = _configuration["Gemini:Model"] ?? "gemini-2.5-flash";

        if (string.IsNullOrWhiteSpace(cleApi))
            return HealthCheckResult.Degraded("La clé API Gemini n'est pas configurée.");

        using var delai = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        delai.CancelAfter(DelaiMaximum);

        try
        {
            var client = _fabriqueHttp.CreateClient(NomClientHttp);
            var url = $"https://generativelanguage.googleapis.com/v1beta/models/{Uri.EscapeDataString(modele)}?key={Uri.EscapeDataString(cleApi)}";
            using var reponse = await client.GetAsync(url, delai.Token);
            if (reponse.IsSuccessStatusCode)
                return HealthCheckResult.Healthy("L'API Gemini est accessible.");

            return HealthCheckResult.Unhealthy($"L'API Gemini a répondu {(int)reponse.StatusCode}.");
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return HealthCheckResult.Unhealthy("L'API Gemini n'a pas répondu à temps.");
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy("L'API Gemini est inaccessible.", ex);
        }
    }
}
