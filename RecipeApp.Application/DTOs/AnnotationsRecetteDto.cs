namespace RecipeApp.Application.DTOs;

/// <summary>Favori et note personnelle de l'utilisateur connecté sur une recette.</summary>
public class AnnotationsRecetteDto
{
    public bool EstFavori { get; set; }
    public string? Note { get; set; }
    public int? Evaluation { get; set; }
    public DateTime? DateModificationNote { get; set; }
}
