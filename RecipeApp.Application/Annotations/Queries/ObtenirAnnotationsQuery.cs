using MediatR;
using RecipeApp.Application.DTOs;
using RecipeApp.Domain.Interfaces;

namespace RecipeApp.Application.Annotations.Queries;

/// <summary>Favori et note de l'utilisateur sur une recette (données privées de l'utilisateur).</summary>
public record ObtenirAnnotationsQuery(Guid RecetteId, Guid UtilisateurId) : IRequest<AnnotationsRecetteDto>;

public class ObtenirAnnotationsQueryHandler : IRequestHandler<ObtenirAnnotationsQuery, AnnotationsRecetteDto>
{
    private readonly IAnnotationsRepository _annotations;

    public ObtenirAnnotationsQueryHandler(IAnnotationsRepository annotations)
    {
        _annotations = annotations;
    }

    public async Task<AnnotationsRecetteDto> Handle(ObtenirAnnotationsQuery requete, CancellationToken annulation)
    {
        var estFavori = await _annotations.EstFavoriAsync(requete.UtilisateurId, requete.RecetteId, annulation);
        var note = await _annotations.ObtenirNoteAsync(requete.UtilisateurId, requete.RecetteId, annulation);

        return new AnnotationsRecetteDto
        {
            EstFavori = estFavori,
            Note = note?.Texte,
            Evaluation = note?.Evaluation,
            DateModificationNote = note?.DateModification
        };
    }
}
