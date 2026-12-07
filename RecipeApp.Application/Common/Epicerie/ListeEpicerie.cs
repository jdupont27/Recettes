using System.Globalization;
using System.Text;
using RecipeApp.Application.DTOs;
using RecipeApp.Domain.Enums;

namespace RecipeApp.Application.Common.Epicerie;

/// <summary>Une ligne de la liste d'épicerie : un ingrédient et la quantité totale à acheter.</summary>
/// <param name="Nom">Nom de l'ingrédient (tel qu'écrit dans la première recette).</param>
/// <param name="Quantite">Quantité totale lisible, ex. « 750 ml », « 3 + 250 g », « au goût ».</param>
/// <param name="Recettes">Recettes qui utilisent cet ingrédient.</param>
public record ArticleEpicerie(string Nom, string Quantite, IReadOnlyList<string> Recettes);

/// <summary>Ingrédients d'une recette sélectionnée, avec le facteur de quantité voulu (ex. 2 = recette doublée).</summary>
public record RecettePourEpicerie(string Titre, IReadOnlyList<IngredientDto> Ingredients, decimal Facteur = 1);

/// <summary>
/// Regroupe les ingrédients de plusieurs recettes : même nom (sans tenir compte de la casse ni des accents)
/// et même famille d'unités (volume, masse, autre) sont additionnés.
/// </summary>
public static class ListeEpicerie
{
    private enum Famille { Volume, Masse, Autre }

    public static IReadOnlyList<ArticleEpicerie> Construire(IEnumerable<RecettePourEpicerie> recettes, CultureInfo? culture = null)
    {
        culture ??= CultureInfo.CurrentCulture;
        var articles = new Dictionary<string, Accumulateur>();

        foreach (var recette in recettes)
        {
            foreach (var ingredient in recette.Ingredients)
            {
                if (string.IsNullOrWhiteSpace(ingredient.Nom))
                    continue;

                var cle = Normaliser(ingredient.Nom);
                if (!articles.TryGetValue(cle, out var article))
                    articles[cle] = article = new Accumulateur(ingredient.Nom.Trim());

                article.Ajouter(ingredient, recette.Facteur, recette.Titre);
            }
        }

        return articles.Values
            .OrderBy(a => a.Nom, StringComparer.Create(culture, CompareOptions.IgnoreCase))
            .Select(a => new ArticleEpicerie(a.Nom, a.Formater(culture), a.Recettes))
            .ToList();
    }

    /// <summary>Texte brut (une ligne par article) pour copier la liste dans une autre application.</summary>
    public static string EnTexte(IEnumerable<ArticleEpicerie> articles)
    {
        var texte = new StringBuilder();
        foreach (var article in articles)
        {
            texte.Append("- ");
            if (!string.IsNullOrEmpty(article.Quantite))
                texte.Append(article.Quantite).Append(' ');
            texte.Append(article.Nom).Append('\n');
        }
        return texte.ToString();
    }

    public static string Normaliser(string nom)
    {
        // « œ » et « æ » sont des ligatures que FormD ne décompose pas : « œufs » = « oeufs »
        var decompose = nom.Trim().ToLowerInvariant()
            .Replace("œ", "oe").Replace("æ", "ae")
            .Normalize(NormalizationForm.FormD);
        var sansAccents = new StringBuilder(decompose.Length);
        foreach (var c in decompose)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                sansAccents.Append(c);
        }
        return string.Join(' ', sansAccents.ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries));
    }

    private sealed class Accumulateur(string nom)
    {
        public string Nom { get; } = nom;
        public List<string> Recettes { get; } = new();

        private decimal _millilitres;
        private bool _volumeMetrique;
        private bool _aVolume;
        private decimal _grammes;
        private bool _masseMetrique;
        private bool _aMasse;
        private bool _auGout;
        private readonly Dictionary<UniteIngredient, decimal> _autres = new();

        public void Ajouter(IngredientDto ingredient, decimal facteur, string titre)
        {
            if (!Recettes.Contains(titre))
                Recettes.Add(titre);

            var quantite = ingredient.Quantite * facteur;
            if (ingredient.Unite == UniteIngredient.AuGout || quantite <= 0)
            {
                _auGout = true;
                return;
            }

            switch (FamilleDe(ingredient.Unite))
            {
                case Famille.Volume:
                    _aVolume = true;
                    _millilitres += quantite * MillilitresPar(ingredient.Unite);
                    _volumeMetrique |= ingredient.Unite is UniteIngredient.Millilitres or UniteIngredient.Litres;
                    break;
                case Famille.Masse:
                    _aMasse = true;
                    _grammes += quantite * GrammesPar(ingredient.Unite);
                    _masseMetrique |= ingredient.Unite is UniteIngredient.Grammes or UniteIngredient.Kilogrammes;
                    break;
                default:
                    _autres[ingredient.Unite] = _autres.GetValueOrDefault(ingredient.Unite) + quantite;
                    break;
            }
        }

        public string Formater(CultureInfo culture)
        {
            var parties = new List<string>();

            foreach (var (unite, quantite) in _autres.OrderBy(a => a.Key))
                parties.Add(Texte(quantite, unite, culture));

            if (_aVolume)
            {
                // Si une recette donnait des ml/L, on reste en métrique; sinon en tasses/cuillères
                var (q, u) = _volumeMetrique
                    ? (_millilitres >= 1000 ? (_millilitres / 1000, UniteIngredient.Litres) : (_millilitres, UniteIngredient.Millilitres))
                    : (_millilitres >= 60 ? (_millilitres / 250, UniteIngredient.Tasse)
                        : _millilitres >= 15 ? (_millilitres / 15, UniteIngredient.CuillereSoupe)
                        : (_millilitres / 5, UniteIngredient.CuillereThe));
                parties.Add(Texte(q, u, culture));
            }

            if (_aMasse)
            {
                var (q, u) = _masseMetrique
                    ? (_grammes >= 1000 ? (_grammes / 1000, UniteIngredient.Kilogrammes) : (_grammes, UniteIngredient.Grammes))
                    : (_grammes >= 453.592m ? (_grammes / 453.592m, UniteIngredient.Livres) : (_grammes / 28.3495m, UniteIngredient.Onces));
                parties.Add(Texte(q, u, culture));
            }

            var resultat = string.Join(" + ", parties);
            if (_auGout)
                resultat = parties.Count == 0 ? "au goût" : $"{resultat} (+ au goût)";
            return resultat;
        }
    }

    private static Famille FamilleDe(UniteIngredient unite) => unite switch
    {
        UniteIngredient.Millilitres or UniteIngredient.Litres or UniteIngredient.Tasse
            or UniteIngredient.CuillereSoupe or UniteIngredient.CuillereThe => Famille.Volume,
        UniteIngredient.Grammes or UniteIngredient.Kilogrammes or UniteIngredient.Livres or UniteIngredient.Onces => Famille.Masse,
        _ => Famille.Autre
    };

    private static decimal MillilitresPar(UniteIngredient unite) => unite switch
    {
        UniteIngredient.Litres => 1000m,
        UniteIngredient.Tasse => 250m,
        UniteIngredient.CuillereSoupe => 15m,
        UniteIngredient.CuillereThe => 5m,
        _ => 1m
    };

    private static decimal GrammesPar(UniteIngredient unite) => unite switch
    {
        UniteIngredient.Kilogrammes => 1000m,
        UniteIngredient.Livres => 453.592m,
        UniteIngredient.Onces => 28.3495m,
        _ => 1m
    };

    private static string Texte(decimal quantite, UniteIngredient unite, CultureInfo culture)
    {
        var arrondi = quantite >= 10
            ? Math.Round(quantite, 0, MidpointRounding.AwayFromZero)
            : Math.Round(quantite, 2, MidpointRounding.AwayFromZero);
        var nombre = arrondi.ToString("0.##", culture);
        var libelle = unite switch
        {
            UniteIngredient.Tasse => arrondi > 1 ? "tasses" : "tasse",
            UniteIngredient.Grammes => "g",
            UniteIngredient.Kilogrammes => "kg",
            UniteIngredient.Millilitres => "ml",
            UniteIngredient.Litres => "L",
            UniteIngredient.CuillereSoupe => "c. à soupe",
            UniteIngredient.CuillereThe => "c. à thé",
            UniteIngredient.Livres => "lb",
            UniteIngredient.Onces => "oz",
            UniteIngredient.Pincee => arrondi > 1 ? "pincées" : "pincée",
            _ => string.Empty
        };
        return string.IsNullOrEmpty(libelle) ? nombre : $"{nombre} {libelle}";
    }
}
