using MediatR;
using RecipeApp.Application.Common.Securite;
using RecipeApp.Domain.Interfaces;

namespace RecipeApp.Application.Annotations.Commands;

/// <summary>Ajoute ou retire une recette des favoris; retourne le nouvel état.</summary>
public record BasculerFavoriCommand(Guid RecetteId, Guid UtilisateurId) : IRequest<bool>;

public class BasculerFavoriCommandHandler : IRequestHandler<BasculerFavoriCommand, bool>
{
    private readonly IRecetteRepository _recettes;
    private readonly IAnnotationsRepository _annotations;

    public BasculerFavoriCommandHandler(IRecetteRepository recettes, IAnnotationsRepository annotations)
    {
        _recettes = recettes;
        _annotations = annotations;
    }

    public async Task<bool> Handle(BasculerFavoriCommand commande, CancellationToken annulation)
    {
        var recette = await _recettes.ObtenirParIdAsync(commande.RecetteId, annulation)
            ?? throw new KeyNotFoundException($"Recette {commande.RecetteId} introuvable.");
        if (!DroitsRecette.PeutLire(recette, commande.UtilisateurId))
            throw new UnauthorizedAccessException("Vous n'avez pas accès à cette recette.");

        return await _annotations.BasculerFavoriAsync(commande.UtilisateurId, commande.RecetteId, annulation);
    }
}
