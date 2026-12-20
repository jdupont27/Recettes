namespace RecipeApp.Application.Exceptions;

/// <summary>Erreur survenue pendant la génération d'une image de recette par l'IA. Le message est affichable à l'utilisateur.</summary>
public class GenerationImageException : Exception
{
    public GenerationImageException(string message) : base(message)
    {
    }
}
