using System.Collections.Concurrent;

namespace RecipeApp.Application.Common.Limitation;

/// <summary>Limiteur à fenêtre fixe, en mémoire, partagé par toute l'application (singleton).</summary>
public class LimiteurAppelsIA
{
    private readonly TimeProvider _horloge;
    private readonly ConcurrentDictionary<(PolitiqueLimiteIA, string), Fenetre> _fenetres = new();

    public LimiteurAppelsIA(TimeProvider horloge)
    {
        _horloge = horloge;
    }

    public static (int Limite, TimeSpan Duree) Regle(PolitiqueLimiteIA politique) => politique switch
    {
        PolitiqueLimiteIA.Photo => (10, TimeSpan.FromMinutes(1)),
        PolitiqueLimiteIA.Video => (3, TimeSpan.FromMinutes(5)),
        _ => (10, TimeSpan.FromMinutes(1))
    };

    /// <summary>
    /// Comptabilise un appel. Retourne <c>null</c> s'il est permis, sinon le délai avant de pouvoir réessayer.
    /// </summary>
    public TimeSpan? Consommer(PolitiqueLimiteIA politique, string cle)
    {
        var (limite, duree) = Regle(politique);
        var maintenant = _horloge.GetUtcNow();
        var fenetre = _fenetres.GetOrAdd((politique, cle), _ => new Fenetre(maintenant));

        lock (fenetre)
        {
            if (maintenant - fenetre.Debut >= duree)
            {
                fenetre.Debut = maintenant;
                fenetre.Compte = 0;
            }

            if (fenetre.Compte >= limite)
                return fenetre.Debut + duree - maintenant;

            fenetre.Compte++;
            return null;
        }
    }

    private sealed class Fenetre(DateTimeOffset debut)
    {
        public DateTimeOffset Debut { get; set; } = debut;
        public int Compte { get; set; }
    }
}
