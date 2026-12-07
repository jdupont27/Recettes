using RecipeApp.Domain.Entities;
using RecipeApp.Domain.Enums;

namespace RecipeApp.Application.Common.Securite;

/// <summary>Règles d'accès en lecture aux recettes (mêmes règles que ObtenirRecetteParIdQuery).</summary>
public static class DroitsRecette
{
    public static bool PeutLire(Recette recette, Guid? utilisateurId) => recette.Visibilite switch
    {
        Visibilite.Publique => true,
        Visibilite.Privee => recette.AuteurId == utilisateurId,
        Visibilite.Partagee => recette.AuteurId == utilisateurId
            || recette.Partages.Any(p => p.UtilisateurId == utilisateurId),
        _ => false
    };
}
