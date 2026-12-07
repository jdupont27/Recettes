using MediatR;
using RecipeApp.Application.DTOs;

namespace RecipeApp.Application.Nutrition.Commands.EstimerValeurNutritive;

/// <summary>
/// Retourne la valeur nutritive d'une recette : depuis le cache en base si elle est à jour,
/// sinon (pour l'auteur seulement) en la faisant estimer par l'IA puis en l'enregistrant.
/// </summary>
/// <param name="RecetteId">Recette visée.</param>
/// <param name="UtilisateurConnecteId">Utilisateur courant (null si anonyme).</param>
/// <param name="Forcer">Ignore le cache et relance l'estimation (réservé à l'auteur).</param>
public record EstimerValeurNutritiveCommand(Guid RecetteId, Guid? UtilisateurConnecteId, bool Forcer = false)
    : IRequest<ValeurNutritiveDto?>;
