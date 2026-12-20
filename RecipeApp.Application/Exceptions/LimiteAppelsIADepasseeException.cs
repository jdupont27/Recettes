namespace RecipeApp.Application.Exceptions;

/// <summary>Levée quand un utilisateur dépasse sa limite d'appels à l'IA.</summary>
public class LimiteAppelsIADepasseeException : Exception
{
    public TimeSpan DelaiAvantNouvelEssai { get; }

    public LimiteAppelsIADepasseeException(TimeSpan delai)
        : base($"Trop d'analyses en peu de temps. Réessayez dans {Math.Max(1, (int)Math.Ceiling(delai.TotalSeconds))} secondes.")
    {
        DelaiAvantNouvelEssai = delai;
    }
}
