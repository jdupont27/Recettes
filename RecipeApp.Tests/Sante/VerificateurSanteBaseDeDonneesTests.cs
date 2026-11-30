using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NSubstitute;
using RecipeApp.Infrastructure.Persistence;
using RecipeApp.Web.Sante;

namespace RecipeApp.Tests.Sante;

public class VerificateurSanteBaseDeDonneesTests
{
    [Fact]
    public async Task CheckHealthAsync_QuandLaFabriqueEchoue_RetourneUnhealthy()
    {
        var fabrique = Substitute.For<IDbContextFactory<AppDbContext>>();
        fabrique.CreateDbContextAsync(Arg.Any<CancellationToken>())
            .Returns(_ => Task.FromException<AppDbContext>(new InvalidOperationException("connexion refusée")));
        var verificateur = new VerificateurSanteBaseDeDonnees(fabrique);

        var resultat = await verificateur.CheckHealthAsync(new HealthCheckContext());

        Assert.Equal(HealthStatus.Unhealthy, resultat.Status);
        Assert.Equal("La base de données est inaccessible.", resultat.Description);
    }
}
