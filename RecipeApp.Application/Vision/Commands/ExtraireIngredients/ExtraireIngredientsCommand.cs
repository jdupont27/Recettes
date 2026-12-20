using MediatR;
using RecipeApp.Application.Common.Limitation;
using RecipeApp.Application.DTOs;

namespace RecipeApp.Application.Vision.Commands.ExtraireIngredients;

public record ExtraireIngredientsCommand : IRequest<RecetteExtraiteDto>, IAppelIALimite
{
    public List<ImageAnalyseeDto> Images { get; init; } = new();
    public Guid? DemandeurId { get; init; }
    public PolitiqueLimiteIA Politique => PolitiqueLimiteIA.Photo;
}
