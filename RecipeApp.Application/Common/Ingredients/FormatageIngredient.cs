using System.Globalization;
using RecipeApp.Domain.Enums;

namespace RecipeApp.Application.Common.Ingredients;

/// <summary>Mise à l'échelle et affichage lisible des quantités d'ingrédients.</summary>
public static class FormatageIngredient
{
    private static readonly (decimal Valeur, string Glyphe)[] Fractions =
    [
        (1m / 8, "⅛"), (1m / 4, "¼"), (1m / 3, "⅓"), (1m / 2, "½"), (2m / 3, "⅔"), (3m / 4, "¾")
    ];

    /// <summary>Quantité pour un autre nombre de portions (proportionnelle).</summary>
    public static decimal MettreAEchelle(decimal quantite, int portionsOriginales, int portionsVoulues)
    {
        if (portionsOriginales <= 0 || portionsVoulues <= 0 || portionsOriginales == portionsVoulues)
            return quantite;
        return quantite * portionsVoulues / portionsOriginales;
    }

    /// <summary>Texte de quantité + unité, ex. « 1 ½ tasse », « 250 g », « au goût ».</summary>
    public static string Formater(decimal quantite, UniteIngredient unite, CultureInfo? culture = null)
    {
        culture ??= CultureInfo.CurrentCulture;

        if (unite == UniteIngredient.AuGout)
            return "au goût";
        if (quantite <= 0)
            return string.Empty;

        var nombre = UtiliseFractions(unite) ? FormaterAvecFraction(quantite, culture) : FormaterDecimal(quantite, culture);
        var libelle = Libelle(unite, quantite);
        return string.IsNullOrEmpty(libelle) ? nombre : $"{nombre} {libelle}";
    }

    public static string Libelle(UniteIngredient unite, decimal quantite = 1) => unite switch
    {
        UniteIngredient.Tasse => quantite > 1 ? "tasses" : "tasse",
        UniteIngredient.Grammes => "g",
        UniteIngredient.Kilogrammes => "kg",
        UniteIngredient.Millilitres => "ml",
        UniteIngredient.Litres => "L",
        UniteIngredient.CuillereSoupe => "c. à soupe",
        UniteIngredient.CuillereThe => "c. à thé",
        UniteIngredient.Livres => "lb",
        UniteIngredient.Onces => "oz",
        UniteIngredient.Pincee => quantite > 1 ? "pincées" : "pincée",
        UniteIngredient.AuGout => "au goût",
        _ => string.Empty
    };

    private static bool UtiliseFractions(UniteIngredient unite) => unite is
        UniteIngredient.Tasse or UniteIngredient.CuillereSoupe or UniteIngredient.CuillereThe
        or UniteIngredient.Pincee or UniteIngredient.Unite or UniteIngredient.Livres;

    private static string FormaterAvecFraction(decimal quantite, CultureInfo culture)
    {
        var entier = Math.Floor(quantite);
        var reste = quantite - entier;

        if (reste < 0.04m)
            return entier.ToString("0", culture);
        if (reste > 0.96m)
            return (entier + 1).ToString("0", culture);

        var (valeur, glyphe) = Fractions.MinBy(f => Math.Abs(f.Valeur - reste));
        if (Math.Abs(valeur - reste) > 0.04m)
            return FormaterDecimal(quantite, culture);

        return entier == 0 ? glyphe : $"{entier.ToString("0", culture)} {glyphe}";
    }

    private static string FormaterDecimal(decimal quantite, CultureInfo culture)
    {
        var arrondi = quantite >= 10
            ? Math.Round(quantite, 0, MidpointRounding.AwayFromZero)
            : Math.Round(quantite, 2, MidpointRounding.AwayFromZero);
        return arrondi.ToString("0.##", culture);
    }
}
