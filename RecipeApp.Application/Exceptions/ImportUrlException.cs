namespace RecipeApp.Application.Exceptions;

/// <summary>Erreur d'import d'une recette depuis une URL, avec un message destiné à l'utilisateur.</summary>
public class ImportUrlException : Exception
{
    public ImportUrlException(string message, Exception? interne = null) : base(message, interne) { }
}
