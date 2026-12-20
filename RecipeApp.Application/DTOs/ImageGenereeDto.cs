namespace RecipeApp.Application.DTOs;

/// <summary>Image produite par l'IA, prête à être prévisualisée puis enregistrée avec la recette.</summary>
public class ImageGenereeDto
{
    public string Base64 { get; set; } = string.Empty;
    public string TypeMime { get; set; } = "image/png";
}
