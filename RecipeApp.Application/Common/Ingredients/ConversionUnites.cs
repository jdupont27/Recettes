using RecipeApp.Domain.Enums;

namespace RecipeApp.Application.Common.Ingredients;

/// <summary>Système d'unités choisi pour l'affichage des ingrédients.</summary>
public enum SystemeUnites
{
    Original,
    Metrique,
    Imperial
}

/// <summary>
/// Conversion des quantités entre les systèmes métrique et impérial (mesures de cuisine canadiennes :
/// 1 tasse = 250 ml, 1 c. à soupe = 15 ml, 1 c. à thé = 5 ml).
/// Les cuillères, pincées, unités et « au goût » ne sont jamais converties.
/// </summary>
public static class ConversionUnites
{
    private const decimal MlParTasse = 250m;
    private const decimal MlParCuillereSoupe = 15m;
    private const decimal MlParCuillereThe = 5m;
    private const decimal GParLivre = 453.592m;
    private const decimal GParOnce = 28.3495m;

    public static (decimal Quantite, UniteIngredient Unite) Convertir(decimal quantite, UniteIngredient unite, SystemeUnites cible)
    {
        if (cible == SystemeUnites.Original || quantite <= 0)
            return (quantite, unite);

        if (EnMillilitres(quantite, unite) is { } ml && unite is not (UniteIngredient.CuillereSoupe or UniteIngredient.CuillereThe))
            return cible == SystemeUnites.Metrique ? VolumeMetrique(ml) : VolumeImperial(ml);

        if (EnGrammes(quantite, unite) is { } g)
            return cible == SystemeUnites.Metrique ? MasseMetrique(g) : MasseImperiale(g);

        return (quantite, unite);
    }

    /// <summary>Volume en millilitres, ou null si l'unité n'est pas un volume.</summary>
    public static decimal? EnMillilitres(decimal quantite, UniteIngredient unite) => unite switch
    {
        UniteIngredient.Millilitres => quantite,
        UniteIngredient.Litres => quantite * 1000m,
        UniteIngredient.Tasse => quantite * MlParTasse,
        UniteIngredient.CuillereSoupe => quantite * MlParCuillereSoupe,
        UniteIngredient.CuillereThe => quantite * MlParCuillereThe,
        _ => null
    };

    /// <summary>Masse en grammes, ou null si l'unité n'est pas une masse.</summary>
    public static decimal? EnGrammes(decimal quantite, UniteIngredient unite) => unite switch
    {
        UniteIngredient.Grammes => quantite,
        UniteIngredient.Kilogrammes => quantite * 1000m,
        UniteIngredient.Livres => quantite * GParLivre,
        UniteIngredient.Onces => quantite * GParOnce,
        _ => null
    };

    private static (decimal, UniteIngredient) VolumeMetrique(decimal ml) =>
        ml >= 1000m ? (ml / 1000m, UniteIngredient.Litres) : (ml, UniteIngredient.Millilitres);

    private static (decimal, UniteIngredient) VolumeImperial(decimal ml)
    {
        if (ml >= MlParTasse / 4)
            return (ml / MlParTasse, UniteIngredient.Tasse);
        if (ml >= MlParCuillereSoupe)
            return (ml / MlParCuillereSoupe, UniteIngredient.CuillereSoupe);
        return (ml / MlParCuillereThe, UniteIngredient.CuillereThe);
    }

    private static (decimal, UniteIngredient) MasseMetrique(decimal g) =>
        g >= 1000m ? (g / 1000m, UniteIngredient.Kilogrammes) : (g, UniteIngredient.Grammes);

    private static (decimal, UniteIngredient) MasseImperiale(decimal g) =>
        g >= GParLivre ? (g / GParLivre, UniteIngredient.Livres) : (g / GParOnce, UniteIngredient.Onces);
}
