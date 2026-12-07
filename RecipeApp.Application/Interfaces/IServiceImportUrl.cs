using RecipeApp.Application.DTOs;

namespace RecipeApp.Application.Interfaces;

/// <summary>Importe une recette depuis la page web d'un site de recettes.</summary>
public interface IServiceImportUrl
{
    /// <exception cref="Exceptions.ImportUrlException">Page inaccessible ou sans recette exploitable.</exception>
    Task<RecetteExtraiteDto> ImporterAsync(Uri url, CancellationToken annulation = default);
}
