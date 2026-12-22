using Amazon.S3;
using Amazon.S3.Model;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using RecipeApp.Application.Interfaces;

namespace RecipeApp.Infrastructure.Services;

/// <summary>
/// Service de stockage d'images sur Amazon S3 ou sur un service compatible S3
/// (ex. Cloudflare R2, activé par <c>AWS:ServiceUrl</c>).
/// </summary>
public class ServiceFichiersS3 : IServiceFichiers
{
    private readonly IAmazonS3 _s3;
    private readonly string _bucketName;
    private readonly string _adressePublique;
    private readonly string _prefixeChemin;
    private readonly bool _compatibleS3;
    private readonly ILogger<ServiceFichiersS3> _logger;

    public ServiceFichiersS3(IAmazonS3 s3, IConfiguration configuration, ILogger<ServiceFichiersS3> logger)
    {
        _s3 = s3;
        _bucketName = configuration["AWS:BucketName"] ?? throw new InvalidOperationException("AWS:BucketName manquant.");
        _logger = logger;
        _compatibleS3 = !string.IsNullOrWhiteSpace(configuration["AWS:ServiceUrl"]);

        var adressePublique = configuration["AWS:PublicBaseUrl"];
        if (string.IsNullOrWhiteSpace(adressePublique))
        {
            if (_compatibleS3)
                throw new InvalidOperationException(
                    "AWS:PublicBaseUrl est requis avec AWS:ServiceUrl (adresse publique des photos, ex. https://pub-xxxx.r2.dev).");

            adressePublique = $"https://{_bucketName}.s3.amazonaws.com";
        }

        _adressePublique = adressePublique.TrimEnd('/');
        _prefixeChemin = new Uri(_adressePublique).AbsolutePath.Trim('/');
    }

    public async Task<string> SauvegarderImageAsync(string imageBase64, string typeMime, CancellationToken annulation = default)
    {
        var extension = typeMime switch
        {
            "image/png" => "png",
            "image/gif" => "gif",
            "image/webp" => "webp",
            _ => "jpg"
        };

        var cle = $"recettes/{Guid.NewGuid()}.{extension}";
        var octets = Convert.FromBase64String(imageBase64);

        using var flux = new MemoryStream(octets);

        var requete = new PutObjectRequest
        {
            BucketName = _bucketName,
            Key = cle,
            InputStream = flux,
            ContentType = typeMime
        };

        if (_compatibleS3)
        {
            // Cloudflare R2 ne prend pas en charge la signature SigV4 en flux
            // utilisée par défaut par AWSSDK.S3 : ces deux options sont requises.
            requete.DisablePayloadSigning = true;
            requete.DisableDefaultChecksumValidation = true;
        }

        await _s3.PutObjectAsync(requete, annulation);

        var url = $"{_adressePublique}/{cle}";
        _logger.LogInformation("Image sauvegardée sur S3 : {Url}", url);
        return url;
    }

    public async Task SupprimerImageAsync(string cheminImage, CancellationToken annulation = default)
    {
        if (!cheminImage.StartsWith("https://"))
            return; // Chemin local — rien à supprimer sur S3

        try
        {
            var cle = ExtraireCle(cheminImage);

            await _s3.DeleteObjectAsync(_bucketName, cle, annulation);
            _logger.LogInformation("Image supprimée de S3 : {Cle}", cle);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Impossible de supprimer l'image S3 : {Chemin}", cheminImage);
        }
    }

    /// <summary>
    /// Retrouve la clé de l'objet à partir de l'adresse de la photo, en retirant
    /// le chemin éventuel de <c>AWS:PublicBaseUrl</c> (ex. https://cdn.exemple.com/photos).
    /// </summary>
    private string ExtraireCle(string cheminImage)
    {
        var chemin = new Uri(cheminImage).AbsolutePath.TrimStart('/');

        if (_prefixeChemin.Length > 0 && chemin.StartsWith(_prefixeChemin + "/", StringComparison.Ordinal))
            chemin = chemin[(_prefixeChemin.Length + 1)..];

        return chemin;
    }
}
