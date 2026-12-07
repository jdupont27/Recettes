using RecipeApp.Domain.Entities;

namespace RecipeApp.Domain.Interfaces;

/// <summary>Favoris et notes personnelles des utilisateurs sur les recettes.</summary>
public interface IAnnotationsRepository
{
    Task<bool> EstFavoriAsync(Guid utilisateurId, Guid recetteId, CancellationToken annulation = default);

    /// <summary>Ajoute ou retire le favori; retourne le nouvel état.</summary>
    Task<bool> BasculerFavoriAsync(Guid utilisateurId, Guid recetteId, CancellationToken annulation = default);

    /// <summary>Recettes favorites encore visibles par l'utilisateur, les plus récemment ajoutées d'abord.</summary>
    Task<IReadOnlyList<Recette>> ObtenirRecettesFavoritesAsync(Guid utilisateurId, CancellationToken annulation = default);

    Task<NotePersonnelle?> ObtenirNoteAsync(Guid utilisateurId, Guid recetteId, CancellationToken annulation = default);

    /// <summary>Crée ou met à jour la note; la supprime si elle est vide (ni texte ni évaluation).</summary>
    Task EnregistrerNoteAsync(NotePersonnelle note, CancellationToken annulation = default);
}
