namespace RecipeApp.Application.DTOs;

/// <summary>Valeur nutritive estimée, par portion. Les valeurs nulles sont inconnues.</summary>
public class ValeurNutritiveDto
{
    /// <summary>Poids approximatif d'une portion (g).</summary>
    public decimal? PortionGrammes { get; set; }
    public decimal? Calories { get; set; }
    /// <summary>g</summary>
    public decimal? Lipides { get; set; }
    /// <summary>g</summary>
    public decimal? LipidesSatures { get; set; }
    /// <summary>g</summary>
    public decimal? LipidesTrans { get; set; }
    /// <summary>mg</summary>
    public decimal? Cholesterol { get; set; }
    /// <summary>mg</summary>
    public decimal? Sodium { get; set; }
    /// <summary>g</summary>
    public decimal? Glucides { get; set; }
    /// <summary>g</summary>
    public decimal? Fibres { get; set; }
    /// <summary>g</summary>
    public decimal? Sucres { get; set; }
    /// <summary>g</summary>
    public decimal? Proteines { get; set; }
    /// <summary>mg</summary>
    public decimal? Potassium { get; set; }
    /// <summary>mg</summary>
    public decimal? Calcium { get; set; }
    /// <summary>mg</summary>
    public decimal? Fer { get; set; }
    /// <summary>µg ÉAR</summary>
    public decimal? VitamineA { get; set; }
    /// <summary>mg</summary>
    public decimal? VitamineC { get; set; }
    /// <summary>µg</summary>
    public decimal? VitamineD { get; set; }
    /// <summary>mg</summary>
    public decimal? Magnesium { get; set; }

    public string? Remarques { get; set; }
    public string? Modele { get; set; }
    public DateTime DateEstimation { get; set; }

    /// <summary>Faux si les ingrédients ou les portions ont changé depuis l'estimation.</summary>
    public bool EstAJour { get; set; } = true;
}
