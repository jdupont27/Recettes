using System.Text.RegularExpressions;
using Npgsql;

namespace RecipeApp.Infrastructure.Persistence;

/// <summary>
/// Accepte une chaîne de connexion PostgreSQL sous forme clé=valeur (format Npgsql)
/// ou sous forme d'URI (format fourni par Aiven : postgres://user:mdp@hote:port/bd?sslmode=require).
/// Applique aussi un petit pool de connexions par défaut : le plan gratuit d'Aiven
/// n'a que 1 Go de RAM et 20 connexions max, alors que Npgsql en permet 100 par défaut.
/// </summary>
public static class ChaineConnexionPostgres
{
    /// <summary>Connexions max par instance de l'app (sauf si la chaîne précise "Maximum Pool Size").</summary>
    public const int TaillePoolMaxParDefaut = 5;

    /// <summary>Secondes avant de fermer une connexion inactive du pool.</summary>
    public const int DureeVieInactiveParDefaut = 60;

    public static string Normaliser(string chaine)
    {
        chaine = chaine.Trim();

        var constructeur = chaine.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase) ||
                           chaine.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase)
            ? DepuisUri(chaine)
            : new NpgsqlConnectionStringBuilder(chaine);

        AppliquerPoolParDefaut(constructeur, chaine);

        return constructeur.ConnectionString;
    }

    private static void AppliquerPoolParDefaut(NpgsqlConnectionStringBuilder constructeur, string chaineOriginale)
    {
        if (!Regex.IsMatch(chaineOriginale, @"max(imum)?\s*pool\s*size", RegexOptions.IgnoreCase))
            constructeur.MaxPoolSize = TaillePoolMaxParDefaut;

        if (!Regex.IsMatch(chaineOriginale, @"connection\s*idle\s*lifetime", RegexOptions.IgnoreCase))
            constructeur.ConnectionIdleLifetime = DureeVieInactiveParDefaut;
    }

    private static NpgsqlConnectionStringBuilder DepuisUri(string chaine)
    {
        var uri = new Uri(chaine);
        var infosUtilisateur = uri.UserInfo.Split(':', 2);

        var constructeur = new NpgsqlConnectionStringBuilder
        {
            Host = uri.Host,
            Port = uri.Port > 0 ? uri.Port : 5432,
            Database = Uri.UnescapeDataString(uri.AbsolutePath.TrimStart('/')),
            Username = Uri.UnescapeDataString(infosUtilisateur[0]),
            SslMode = SslMode.Require
        };

        if (infosUtilisateur.Length > 1)
            constructeur.Password = Uri.UnescapeDataString(infosUtilisateur[1]);

        foreach (var parametre in uri.Query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            var morceaux = parametre.Split('=', 2);
            if (morceaux.Length != 2 || !morceaux[0].Equals("sslmode", StringComparison.OrdinalIgnoreCase))
                continue;

            constructeur.SslMode = Uri.UnescapeDataString(morceaux[1]).ToLowerInvariant() switch
            {
                "disable" => SslMode.Disable,
                "allow" => SslMode.Allow,
                "prefer" => SslMode.Prefer,
                "verify-ca" => SslMode.VerifyCA,
                "verify-full" => SslMode.VerifyFull,
                _ => SslMode.Require
            };
        }

        return constructeur;
    }
}
