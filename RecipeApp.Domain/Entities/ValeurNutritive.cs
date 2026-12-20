namespace RecipeApp.Domain.Entities;

/// <summary>
/// Valeur nutritive estimée d'une recette, exprimée <b>par portion</b>.
/// Calculée une seule fois (par l'IA) puis mise en cache en base de données.
/// Toutes les valeurs sont optionnelles : l'estimation peut ne pas fournir chaque élément nutritif.
/// </summary>
public class ValeurNutritive
{
    /// <summary>Clé primaire et étrangère (relation 1-1 avec la recette).</summary>
    public Guid RecetteId { get; set; }

    /// <summary>Poids approximatif d'une portion, en grammes.</summary>
    public decimal? PortionGrammes { get; set; }

    // Éléments du tableau de la valeur nutritive canadien (par portion)
    public decimal? Calories { get; set; }
    /// <summary>Lipides totaux (g).</summary>
    public decimal? Lipides { get; set; }
    /// <summary>Lipides saturés (g).</summary>
    public decimal? LipidesSatures { get; set; }
    /// <summary>Lipides trans (g).</summary>
    public decimal? LipidesTrans { get; set; }
    /// <summary>Cholestérol (mg).</summary>
    public decimal? Cholesterol { get; set; }
    /// <summary>Sodium (mg).</summary>
    public decimal? Sodium { get; set; }
    /// <summary>Glucides totaux (g).</summary>
    public decimal? Glucides { get; set; }
    /// <summary>Fibres (g).</summary>
    public decimal? Fibres { get; set; }
    /// <summary>Sucres (g).</summary>
    public decimal? Sucres { get; set; }
    /// <summary>Protéines (g).</summary>
    public decimal? Proteines { get; set; }
    /// <summary>Potassium (mg).</summary>
    public decimal? Potassium { get; set; }
    /// <summary>Calcium (mg).</summary>
    public decimal? Calcium { get; set; }
    /// <summary>Fer (mg).</summary>
    public decimal? Fer { get; set; }

    // Éléments complémentaires
    /// <summary>Vitamine A (µg ÉAR).</summary>
    public decimal? VitamineA { get; set; }
    /// <summary>Vitamine C (mg).</summary>
    public decimal? VitamineC { get; set; }
    /// <summary>Vitamine D (µg).</summary>
    public decimal? VitamineD { get; set; }
    /// <summary>Magnésium (mg).</summary>
    public decimal? Magnesium { get; set; }

    /// <summary>Hypothèses ou mises en garde fournies avec l'estimation.</summary>
    public string? Remarques { get; set; }

    /// <summary>
    /// Empreinte (SHA-256) des ingrédients et du nombre de portions au moment de l'estimation.
    /// Si la recette change, l'empreinte ne correspond plus et l'estimation est recalculée.
    /// </summary>
    public string Empreinte { get; set; } = string.Empty;

    /// <summary>Modèle d'IA ayant produit l'estimation (ex. gemini-2.5-flash).</summary>
    public string? Modele { get; set; }

    public DateTime DateEstimation { get; set; }

    // Propriété de navigation
    public Recette Recette { get; set; } = null!;
}
