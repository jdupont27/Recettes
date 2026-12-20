using MediatR;
using RecipeApp.Application.Common.Limitation;
using RecipeApp.Application.Exceptions;
using RecipeApp.Application.Interfaces;

namespace RecipeApp.Application.Common.Behaviours;

/// <summary>
/// Applique la limite d'appels à l'IA à toute requête <see cref="IAppelIALimite"/>,
/// y compris celles envoyées directement depuis les composants Blazor (qui contournent
/// le rate limiting ASP.NET des contrôleurs).
/// </summary>
public class LimitationAppelsIABehaviour<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    private readonly LimiteurAppelsIA _limiteur;
    private readonly ICurrentUserService _utilisateurCourant;

    public LimitationAppelsIABehaviour(LimiteurAppelsIA limiteur, ICurrentUserService utilisateurCourant)
    {
        _limiteur = limiteur;
        _utilisateurCourant = utilisateurCourant;
    }

    public async Task<TResponse> Handle(TRequest requete, RequestHandlerDelegate<TResponse> suivant, CancellationToken annulation)
    {
        if (requete is IAppelIALimite appel)
        {
            var cle = (appel.DemandeurId ?? _utilisateurCourant.UtilisateurId)?.ToString() ?? "anonyme";
            var delai = _limiteur.Consommer(appel.Politique, cle);
            if (delai is not null)
                throw new LimiteAppelsIADepasseeException(delai.Value);
        }

        return await suivant();
    }
}
