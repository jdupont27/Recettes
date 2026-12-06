using RecipeApp.Application.DTOs;
using RecipeApp.Domain.Entities;

namespace RecipeApp.Application.Common.Nutrition;

/// <summary>Conversions entre l'entité ValeurNutritive et son DTO.</summary>
public static class MappeurValeurNutritive
{
    public static ValeurNutritiveDto VersDto(ValeurNutritive valeur, bool estAJour) => new()
    {
        PortionGrammes = valeur.PortionGrammes,
        Calories = valeur.Calories,
        Lipides = valeur.Lipides,
        LipidesSatures = valeur.LipidesSatures,
        LipidesTrans = valeur.LipidesTrans,
        Cholesterol = valeur.Cholesterol,
        Sodium = valeur.Sodium,
        Glucides = valeur.Glucides,
        Fibres = valeur.Fibres,
        Sucres = valeur.Sucres,
        Proteines = valeur.Proteines,
        Potassium = valeur.Potassium,
        Calcium = valeur.Calcium,
        Fer = valeur.Fer,
        VitamineA = valeur.VitamineA,
        VitamineC = valeur.VitamineC,
        VitamineD = valeur.VitamineD,
        Magnesium = valeur.Magnesium,
        Remarques = valeur.Remarques,
        Modele = valeur.Modele,
        DateEstimation = valeur.DateEstimation,
        EstAJour = estAJour
    };

    /// <summary>Copie les valeurs estimées dans l'entité (création ou mise à jour du cache).</summary>
    public static void Appliquer(ValeurNutritiveDto source, ValeurNutritive cible)
    {
        cible.PortionGrammes = source.PortionGrammes;
        cible.Calories = source.Calories;
        cible.Lipides = source.Lipides;
        cible.LipidesSatures = source.LipidesSatures;
        cible.LipidesTrans = source.LipidesTrans;
        cible.Cholesterol = source.Cholesterol;
        cible.Sodium = source.Sodium;
        cible.Glucides = source.Glucides;
        cible.Fibres = source.Fibres;
        cible.Sucres = source.Sucres;
        cible.Proteines = source.Proteines;
        cible.Potassium = source.Potassium;
        cible.Calcium = source.Calcium;
        cible.Fer = source.Fer;
        cible.VitamineA = source.VitamineA;
        cible.VitamineC = source.VitamineC;
        cible.VitamineD = source.VitamineD;
        cible.Magnesium = source.Magnesium;
        cible.Remarques = source.Remarques;
        cible.Modele = source.Modele;
    }
}
