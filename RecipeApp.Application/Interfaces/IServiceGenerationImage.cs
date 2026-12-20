using RecipeApp.Application.DTOs;

namespace RecipeApp.Application.Interfaces;

public interface IServiceGenerationImage
{
    /// <summary>Génère une image générique et appétissante du plat à partir de son titre, de sa description et de ses ingrédients.</summary>
    Task<ImageGenereeDto> GenererImageRecetteAsync(
        string titre,
        string? description,
        IReadOnlyList<string> ingredients,
        CancellationToken annulation = default);
}
