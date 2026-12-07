using MediatR;
using RecipeApp.Application.Common.Mappages;
using RecipeApp.Application.DTOs;
using RecipeApp.Domain.Interfaces;

namespace RecipeApp.Application.Annotations.Queries;

/// <summary>Recettes favorites de l'utilisateur (seulement celles qu'il peut encore consulter).</summary>
public record ObtenirRecettesFavoritesQuery(Guid UtilisateurId) : IRequest<List<RecetteDto>>;

public class ObtenirRecettesFavoritesQueryHandler : IRequestHandler<ObtenirRecettesFavoritesQuery, List<RecetteDto>>
{
    private readonly IAnnotationsRepository _annotations;

    public ObtenirRecettesFavoritesQueryHandler(IAnnotationsRepository annotations)
    {
        _annotations = annotations;
    }

    public async Task<List<RecetteDto>> Handle(ObtenirRecettesFavoritesQuery requete, CancellationToken annulation)
    {
        var recettes = await _annotations.ObtenirRecettesFavoritesAsync(requete.UtilisateurId, annulation);
        return recettes.Select(r => MappeurRecette.VersDto(r)).ToList();
    }
}
