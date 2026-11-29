using Amazon.S3;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace RecipeApp.Web.Sante;

/// <summary>Vérifie l'accès au compartiment S3, ou signale le stockage local s'il n'est pas configuré.</summary>
public sealed class VerificateurSanteS3 : IHealthCheck
{
    private static readonly TimeSpan DelaiMaximum = TimeSpan.FromSeconds(3);
    private readonly IServiceProvider _services;
    private readonly IConfiguration _configuration;

    public VerificateurSanteS3(IServiceProvider services, IConfiguration configuration)
    {
        _services = services;
        _configuration = configuration;
    }

    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        var nomBucket = _configuration["AWS:BucketName"];
        var s3 = _services.GetService<IAmazonS3>();

        if (string.IsNullOrWhiteSpace(nomBucket) || s3 is null)
            return HealthCheckResult.Degraded("S3 n'est pas configuré ; le stockage local est utilisé.");

        using var delai = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        delai.CancelAfter(DelaiMaximum);

        try
        {
            await s3.GetBucketLocationAsync(nomBucket, delai.Token);
            return HealthCheckResult.Healthy("Le compartiment S3 est accessible.");
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy("Le compartiment S3 est inaccessible.", ex);
        }
    }
}
