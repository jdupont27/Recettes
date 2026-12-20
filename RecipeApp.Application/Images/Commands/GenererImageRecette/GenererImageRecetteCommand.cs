using MediatR;
using RecipeApp.Application.DTOs;

namespace RecipeApp.Application.Images.Commands.GenererImageRecette;

public record GenererImageRecetteCommand : IRequest<ImageGenereeDto>
{
    public string Titre { get; init; } = string.Empty;
    public string? Description { get; init; }
    public List<string> Ingredients { get; init; } = new();
}
