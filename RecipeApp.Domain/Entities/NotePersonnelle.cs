namespace RecipeApp.Domain.Entities;

/// <summary>Note privée et évaluation qu'un utilisateur garde sur une recette (visible de lui seul).</summary>
public class NotePersonnelle
{
    public Guid UtilisateurId { get; set; }
    public Guid RecetteId { get; set; }

    /// <summary>Texte libre, ex. « Mettre moins de sucre la prochaine fois ».</summary>
    public string? Texte { get; set; }

    /// <summary>Évaluation personnelle de 1 à 5 étoiles (null si aucune).</summary>
    public int? Evaluation { get; set; }

    public DateTime DateModification { get; set; }

    public Recette Recette { get; set; } = null!;
}
