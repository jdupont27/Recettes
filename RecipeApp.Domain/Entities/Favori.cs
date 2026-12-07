namespace RecipeApp.Domain.Entities;

/// <summary>Recette mise en favori par un utilisateur.</summary>
public class Favori
{
    public Guid UtilisateurId { get; set; }
    public Guid RecetteId { get; set; }
    public DateTime DateAjout { get; set; }

    public Recette Recette { get; set; } = null!;
}
