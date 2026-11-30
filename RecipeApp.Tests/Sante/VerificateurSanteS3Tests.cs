using Amazon.S3;
using Amazon.S3.Model;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NSubstitute;
using RecipeApp.Web.Sante;

namespace RecipeApp.Tests.Sante;

public class VerificateurSanteS3Tests
{
    [Fact]
    public async Task CheckHealthAsync_QuandS3NEstPasConfigure_RetourneDegraded()
    {
        var configuration = Substitute.For<IConfiguration>();
        configuration["AWS:BucketName"].Returns((string?)null);
        var services = Substitute.For<IServiceProvider>();
        services.GetService(typeof(IAmazonS3)).Returns((object?)null);
        var verificateur = new VerificateurSanteS3(services, configuration);

        var resultat = await verificateur.CheckHealthAsync(new HealthCheckContext());

        Assert.Equal(HealthStatus.Degraded, resultat.Status);
        Assert.Contains("stockage local", resultat.Description, StringComparison.Ordinal);
    }

    [Fact]
    public async Task CheckHealthAsync_QuandLeBucketEstAccessible_RetourneHealthy()
    {
        var configuration = Substitute.For<IConfiguration>();
        configuration["AWS:BucketName"].Returns("recettesbucket");
        var s3 = Substitute.For<IAmazonS3>();
        s3.GetBucketLocationAsync("recettesbucket", Arg.Any<CancellationToken>())
            .Returns(new GetBucketLocationResponse());
        var services = Substitute.For<IServiceProvider>();
        services.GetService(typeof(IAmazonS3)).Returns(s3);
        var verificateur = new VerificateurSanteS3(services, configuration);

        var resultat = await verificateur.CheckHealthAsync(new HealthCheckContext());

        Assert.Equal(HealthStatus.Healthy, resultat.Status);
        Assert.Equal("Le compartiment S3 est accessible.", resultat.Description);
    }

    [Fact]
    public async Task CheckHealthAsync_QuandS3Echoue_RetourneUnhealthy()
    {
        var configuration = Substitute.For<IConfiguration>();
        configuration["AWS:BucketName"].Returns("recettesbucket");
        var s3 = Substitute.For<IAmazonS3>();
        s3.GetBucketLocationAsync("recettesbucket", Arg.Any<CancellationToken>())
            .Returns(_ => Task.FromException<GetBucketLocationResponse>(new AmazonS3Exception("accès refusé")));
        var services = Substitute.For<IServiceProvider>();
        services.GetService(typeof(IAmazonS3)).Returns(s3);
        var verificateur = new VerificateurSanteS3(services, configuration);

        var resultat = await verificateur.CheckHealthAsync(new HealthCheckContext());

        Assert.Equal(HealthStatus.Unhealthy, resultat.Status);
        Assert.Equal("Le compartiment S3 est inaccessible.", resultat.Description);
    }
}
