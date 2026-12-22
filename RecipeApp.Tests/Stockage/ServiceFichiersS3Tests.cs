using Amazon.S3;
using Amazon.S3.Model;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using RecipeApp.Infrastructure.Services;

namespace RecipeApp.Tests.Stockage;

public class ServiceFichiersS3Tests
{
    private static readonly string ImageBase64 = Convert.ToBase64String(new byte[] { 1, 2, 3 });

    private static IConfiguration Configuration(string? serviceUrl = null, string? adressePublique = null)
    {
        var valeurs = new Dictionary<string, string?> { ["AWS:BucketName"] = "recettesbucket" };
        if (serviceUrl is not null) valeurs["AWS:ServiceUrl"] = serviceUrl;
        if (adressePublique is not null) valeurs["AWS:PublicBaseUrl"] = adressePublique;
        return new ConfigurationBuilder().AddInMemoryCollection(valeurs).Build();
    }

    private static (ServiceFichiersS3 Service, IAmazonS3 S3, List<PutObjectRequest> Envois) Creer(IConfiguration configuration)
    {
        var s3 = Substitute.For<IAmazonS3>();
        var envois = new List<PutObjectRequest>();
        s3.PutObjectAsync(Arg.Do<PutObjectRequest>(envois.Add), Arg.Any<CancellationToken>())
            .Returns(new PutObjectResponse());
        var service = new ServiceFichiersS3(s3, configuration, NullLogger<ServiceFichiersS3>.Instance);
        return (service, s3, envois);
    }

    [Fact]
    public async Task SauvegarderImageAsync_SansServiceUrl_GardeLAdresseAmazonEtLesOptionsParDefaut()
    {
        var (service, _, envois) = Creer(Configuration());

        var url = await service.SauvegarderImageAsync(ImageBase64, "image/png");

        Assert.StartsWith("https://recettesbucket.s3.amazonaws.com/recettes/", url, StringComparison.Ordinal);
        Assert.EndsWith(".png", url, StringComparison.Ordinal);
        var envoi = Assert.Single(envois);
        Assert.NotEqual(true, envoi.DisablePayloadSigning);
        Assert.NotEqual(true, envoi.DisableDefaultChecksumValidation);
    }

    [Fact]
    public async Task SauvegarderImageAsync_AvecServiceUrl_UtiliseLAdressePubliqueEtLesOptionsR2()
    {
        var (service, _, envois) = Creer(Configuration(
            "https://compte.r2.cloudflarestorage.com", "https://pub-abc.r2.dev/"));

        var url = await service.SauvegarderImageAsync(ImageBase64, "image/jpeg");

        Assert.StartsWith("https://pub-abc.r2.dev/recettes/", url, StringComparison.Ordinal);
        var envoi = Assert.Single(envois);
        Assert.Equal("recettesbucket", envoi.BucketName);
        Assert.True(envoi.DisablePayloadSigning);
        Assert.True(envoi.DisableDefaultChecksumValidation);
    }

    [Fact]
    public void Constructeur_AvecServiceUrlSansAdressePublique_LeveUneErreurClaire()
    {
        var exception = Assert.Throws<InvalidOperationException>(() =>
            Creer(Configuration("https://compte.r2.cloudflarestorage.com")));

        Assert.Contains("AWS:PublicBaseUrl", exception.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(null, "https://recettesbucket.s3.amazonaws.com/recettes/photo.jpg")]
    [InlineData("https://pub-abc.r2.dev", "https://pub-abc.r2.dev/recettes/photo.jpg")]
    [InlineData("https://cdn.exemple.com/photos/", "https://cdn.exemple.com/photos/recettes/photo.jpg")]
    public async Task SupprimerImageAsync_RetrouveLaCleDeLObjet(string? adressePublique, string cheminImage)
    {
        var serviceUrl = adressePublique is null ? null : "https://compte.r2.cloudflarestorage.com";
        var (service, s3, _) = Creer(Configuration(serviceUrl, adressePublique));

        await service.SupprimerImageAsync(cheminImage);

        await s3.Received(1).DeleteObjectAsync("recettesbucket", "recettes/photo.jpg", Arg.Any<CancellationToken>());
    }
}
