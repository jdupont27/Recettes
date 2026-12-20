namespace RecipeApp.Application.Common.Limitation;

/// <summary>Politiques de limitation des appels coûteux à l'IA.</summary>
public enum PolitiqueLimiteIA
{
    /// <summary>Analyse de photos : 10 appels par minute.</summary>
    Photo,

    /// <summary>Analyse de vidéos : 3 appels par 5 minutes.</summary>
    Video
}

/// <summary>
/// Marque une requête MediatR qui appelle l'IA et doit être limitée par utilisateur,
/// peu importe qu'elle vienne de l'API REST ou d'une page Blazor.
/// </summary>
public interface IAppelIALimite
{
    PolitiqueLimiteIA Politique { get; }

    /// <summary>Utilisateur à l'origine de l'appel (les pages Blazor n'ont pas de HttpContext fiable).</summary>
    Guid? DemandeurId { get; }
}
