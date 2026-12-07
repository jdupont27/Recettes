using MediatR;
using RecipeApp.Application.DTOs;
using RecipeApp.Application.Exceptions;
using RecipeApp.Application.Interfaces;

namespace RecipeApp.Application.Import.Commands.ImporterDepuisUrl;

public class ImporterDepuisUrlCommandHandler : IRequestHandler<ImporterDepuisUrlCommand, RecetteExtraiteDto>
{
    private readonly IServiceImportUrl _serviceImport;

    public ImporterDepuisUrlCommandHandler(IServiceImportUrl serviceImport)
    {
        _serviceImport = serviceImport;
    }

    public async Task<RecetteExtraiteDto> Handle(ImporterDepuisUrlCommand commande, CancellationToken annulation)
    {
        if (!Uri.TryCreate(commande.Url?.Trim(), UriKind.Absolute, out var url)
            || (url.Scheme != Uri.UriSchemeHttps && url.Scheme != Uri.UriSchemeHttp))
            throw new ImportUrlException("L'adresse doit être un lien web complet (https://...).");

        var hote = url.Host.ToLowerInvariant();
        if (hote.EndsWith("youtube.com") || hote == "youtu.be")
            throw new ImportUrlException("Pour une vidéo YouTube, utilisez l'import par vidéo.");

        var recette = await _serviceImport.ImporterAsync(url, annulation);

        // Mention de la source dans la description
        var source = $"Source : {url}";
        recette.Description = string.IsNullOrWhiteSpace(recette.Description)
            ? source
            : $"{recette.Description}\n\n{source}";
        if (recette.Description.Length > 2000)
            recette.Description = recette.Description[..2000];

        return recette;
    }
}
