using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using RecipeApp.Infrastructure.Persistence;

namespace RecipeApp.Web.Sante;

/// <summary>Vérifie que la base de données PostgreSQL est joignable.</summary>
public sealed class VerificateurSanteBaseDeDonnees : IHealthCheck
{
    private static readonly TimeSpan DelaiMaximum = TimeSpan.FromSeconds(3);
    private readonly IDbContextFactory<AppDbContext> _fabrique;

    public VerificateurSanteBaseDeDonnees(IDbContextFactory<AppDbContext> fabrique)
    {
        _fabrique = fabrique;
    }

    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        using var delai = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        delai.CancelAfter(DelaiMaximum);

        try
        {
            await using var db = await _fabrique.CreateDbContextAsync(delai.Token);
            var accessible = await db.Database.CanConnectAsync(delai.Token);
            return accessible
                ? HealthCheckResult.Healthy("La base de données est accessible.")
                : HealthCheckResult.Unhealthy("La base de données est inaccessible.");
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy("La base de données est inaccessible.", ex);
        }
    }
}
