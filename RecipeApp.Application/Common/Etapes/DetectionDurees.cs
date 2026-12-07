using System.Globalization;
using System.Text.RegularExpressions;

namespace RecipeApp.Application.Common.Etapes;

/// <summary>Durée repérée dans le texte d'une étape (ex. « cuire 20 à 25 minutes »).</summary>
/// <param name="Duree">Durée proposée pour la minuterie (borne basse d'un intervalle).</param>
/// <param name="Texte">Extrait du texte d'origine, pour l'étiquette du bouton.</param>
public record DureeDetectee(TimeSpan Duree, string Texte);

/// <summary>Repère les durées dans le texte des étapes pour proposer des minuteries.</summary>
public static partial class DetectionDurees
{
    [GeneratedRegex(
        @"(?<a>\d+(?:[.,]\d+)?)(?:\s*(?:à|a|-|–|to|ou|or)\s*(?<b>\d+(?:[.,]\d+)?))?\s*(?<u>heures?|hours?|hrs?|h|minutes?|mins?|mn|secondes?|seconds?|secs?|s)(?![\p{L}])(?:\s*(?<m>\d{1,2})(?:\s*(?:minutes?|min|mn)(?![\p{L}]))?)?",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex RegexDuree();

    public static IReadOnlyList<DureeDetectee> Trouver(string? texte)
    {
        if (string.IsNullOrWhiteSpace(texte))
            return [];

        var resultats = new List<DureeDetectee>();
        foreach (Match correspondance in RegexDuree().Matches(texte))
        {
            if (!decimal.TryParse(correspondance.Groups["a"].Value.Replace(',', '.'), NumberStyles.Number, CultureInfo.InvariantCulture, out var valeur))
                continue;

            var unite = correspondance.Groups["u"].Value.ToLowerInvariant();
            var duree = unite[0] switch
            {
                'h' => TimeSpan.FromHours((double)valeur),
                'm' => TimeSpan.FromMinutes((double)valeur),
                _ => TimeSpan.FromSeconds((double)valeur)
            };

            // « 1 h 30 » : minutes supplémentaires après les heures
            if (unite[0] == 'h' && int.TryParse(correspondance.Groups["m"].Value, out var minutes))
                duree += TimeSpan.FromMinutes(minutes);

            if (duree <= TimeSpan.Zero || duree > TimeSpan.FromHours(24))
                continue;
            if (resultats.Any(r => r.Duree == duree))
                continue;

            resultats.Add(new DureeDetectee(duree, correspondance.Value.Trim()));
        }

        return resultats;
    }

    /// <summary>Affichage compact d'une durée : « 1:05:00 », « 25:00 », « 0:45 ».</summary>
    public static string Formater(TimeSpan duree)
    {
        if (duree < TimeSpan.Zero) duree = TimeSpan.Zero;
        return duree.TotalHours >= 1
            ? $"{(int)duree.TotalHours}:{duree.Minutes:00}:{duree.Seconds:00}"
            : $"{duree.Minutes}:{duree.Seconds:00}";
    }
}
