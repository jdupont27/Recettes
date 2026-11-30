using System.Net;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NSubstitute;
using RecipeApp.Web.Sante;

namespace RecipeApp.Tests.Sante;

public class VerificateurSanteGeminiTests
{
    [Fact]
    public async Task CheckHealthAsync_QuandLaCleEstAbsente_RetourneDegraded()
    {
        var configuration = Substitute.For<IConfiguration>();
        configuration["Gemini:ApiKey"].Returns((string?)null);
        var verificateur = new VerificateurSanteGemini(Substitute.For<IHttpClientFactory>(), configuration);

        var resultat = await verificateur.CheckHealthAsync(new HealthCheckContext());

        Assert.Equal(HealthStatus.Degraded, resultat.Status);
        Assert.Contains("n'est pas configurée", resultat.Description, StringComparison.Ordinal);
    }

    [Fact]
    public async Task CheckHealthAsync_QuandLApiRepondOk_RetourneHealthy()
    {
        var verificateur = CreerVerificateur(
            apiKey: "cle-test",
            reponse: new HttpResponseMessage(HttpStatusCode.OK));

        var resultat = await verificateur.CheckHealthAsync(new HealthCheckContext());

        Assert.Equal(HealthStatus.Healthy, resultat.Status);
        Assert.Equal("L'API Gemini est accessible.", resultat.Description);
    }

    [Fact]
    public async Task CheckHealthAsync_QuandLApiRepondErreur_RetourneUnhealthy()
    {
        var verificateur = CreerVerificateur(
            apiKey: "cle-invalide",
            reponse: new HttpResponseMessage(HttpStatusCode.Forbidden));

        var resultat = await verificateur.CheckHealthAsync(new HealthCheckContext());

        Assert.Equal(HealthStatus.Unhealthy, resultat.Status);
        Assert.Equal("L'API Gemini a répondu 403.", resultat.Description);
    }

    private static VerificateurSanteGemini CreerVerificateur(string apiKey, HttpResponseMessage reponse)
    {
        var configuration = Substitute.For<IConfiguration>();
        configuration["Gemini:ApiKey"].Returns(apiKey);
        configuration["Gemini:Model"].Returns("gemini-2.5-flash");

        var fabrique = Substitute.For<IHttpClientFactory>();
        fabrique.CreateClient(VerificateurSanteGemini.NomClientHttp)
            .Returns(new HttpClient(new GestionnaireFixe(reponse)));

        return new VerificateurSanteGemini(fabrique, configuration);
    }

    private sealed class GestionnaireFixe : HttpMessageHandler
    {
        private readonly HttpResponseMessage _reponse;

        public GestionnaireFixe(HttpResponseMessage reponse)
        {
            _reponse = reponse;
        }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            => Task.FromResult(_reponse);
    }
}
