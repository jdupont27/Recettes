using MediatR;
using RecipeApp.Application.DTOs;
using RecipeApp.Application.Interfaces;

namespace RecipeApp.Application.Images.Commands.GenererImageRecette;

public class GenererImageRecetteCommandHandler : IRequestHandler<GenererImageRecetteCommand, ImageGenereeDto>
{
    // Quelques ingrédients suffisent à orienter l'image ; au-delà, le prompt s'allonge sans gain visible.
    public const int NombreMaxIngredients = 12;

    private readonly IServiceGenerationImage _serviceGenerationImage;

    public GenererImageRecetteCommandHandler(IServiceGenerationImage serviceGenerationImage)
    {
        _serviceGenerationImage = serviceGenerationImage;
    }

    public async Task<ImageGenereeDto> Handle(GenererImageRecetteCommand commande, CancellationToken annulation)
    {
        var ingredients = commande.Ingredients
            .Where(i => !string.IsNullOrWhiteSpace(i))
            .Select(i => i.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Take(NombreMaxIngredients)
            .ToList();

        return await _serviceGenerationImage.GenererImageRecetteAsync(
            commande.Titre.Trim(),
            string.IsNullOrWhiteSpace(commande.Description) ? null : commande.Description.Trim(),
            ingredients,
            annulation);
    }
}
