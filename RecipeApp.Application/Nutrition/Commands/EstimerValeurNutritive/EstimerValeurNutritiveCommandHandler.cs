using MediatR;
using RecipeApp.Application.Common.Nutrition;
using RecipeApp.Application.DTOs;
using RecipeApp.Application.Interfaces;
using RecipeApp.Domain.Entities;
using RecipeApp.Domain.Enums;
using RecipeApp.Domain.Interfaces;

namespace RecipeApp.Application.Nutrition.Commands.EstimerValeurNutritive;

public class EstimerValeurNutritiveCommandHandler : IRequestHandler<EstimerValeurNutritiveCommand, ValeurNutritiveDto?>
{
    private readonly IUnitesDeTravail _unitesDeTravail;
    private readonly IServiceNutrition _serviceNutrition;

    public EstimerValeurNutritiveCommandHandler(IUnitesDeTravail unitesDeTravail, IServiceNutrition serviceNutrition)
    {
        _unitesDeTravail = unitesDeTravail;
        _serviceNutrition = serviceNutrition;
    }

    public async Task<ValeurNutritiveDto?> Handle(EstimerValeurNutritiveCommand commande, CancellationToken annulation)
    {
        await using var _ = _unitesDeTravail;

        var recette = await _unitesDeTravail.Recettes.ObtenirParIdAsync(commande.RecetteId, annulation)
            ?? throw new KeyNotFoundException($"Recette {commande.RecetteId} introuvable.");

        if (!PeutLire(recette, commande.UtilisateurConnecteId))
            throw new UnauthorizedAccessException("Vous n'avez pas accès à cette recette.");

        if (commande.Forcer && recette.AuteurId != commande.UtilisateurConnecteId)
            throw new UnauthorizedAccessException("Seul l'auteur peut relancer l'estimation de la valeur nutritive.");

        if (!recette.AfficherValeurNutritive || recette.Ingredients.Count == 0)
            return null;

        var empreinte = EmpreinteNutrition.Calculer(recette);
        var existante = recette.ValeurNutritive;

        // Cache valide : aucun appel à l'IA
        if (existante is not null && existante.Empreinte == empreinte && !commande.Forcer)
            return MappeurValeurNutritive.VersDto(existante, estAJour: true);

        // Seul l'auteur peut déclencher un calcul (écriture en base); les autres voient le cache tel quel
        if (recette.AuteurId != commande.UtilisateurConnecteId)
            return existante is null ? null : MappeurValeurNutritive.VersDto(existante, estAJour: false);

        var ingredients = recette.Ingredients
            .OrderBy(i => i.Ordre)
            .Select(i => new IngredientDto { Id = i.Id, Nom = i.Nom, Quantite = i.Quantite, Unite = i.Unite, Ordre = i.Ordre })
            .ToList();

        var estimee = await _serviceNutrition.EstimerAsync(recette.Titre, recette.NombrePortions, ingredients, annulation);

        // Échec de l'estimation : on conserve l'ancienne valeur (signalée comme périmée) plutôt que rien
        if (estimee is null)
            return existante is null ? null : MappeurValeurNutritive.VersDto(existante, existante.Empreinte == empreinte);

        if (existante is null)
        {
            existante = new ValeurNutritive { RecetteId = recette.Id };
            await _unitesDeTravail.AjouterValeurNutritiveAsync(existante, annulation);
        }

        MappeurValeurNutritive.Appliquer(estimee, existante);
        existante.Empreinte = empreinte;
        existante.DateEstimation = DateTime.UtcNow;

        await _unitesDeTravail.SauvegarderAsync(annulation);

        return MappeurValeurNutritive.VersDto(existante, estAJour: true);
    }

    private static bool PeutLire(Recette recette, Guid? utilisateurId) => recette.Visibilite switch
    {
        Visibilite.Publique => true,
        Visibilite.Privee => recette.AuteurId == utilisateurId,
        Visibilite.Partagee => recette.AuteurId == utilisateurId
            || recette.Partages.Any(p => p.UtilisateurId == utilisateurId),
        _ => false
    };
}
