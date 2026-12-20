using RecipeApp.Application.DTOs;
using RecipeApp.Domain.Enums;
using RecipeApp.Web.Affichage;

namespace RecipeApp.Tests.Affichage;

public class MetaRecetteTests
{
    [Fact]
    public void Resume_AdditionneLesTempsEtAccordeLesPortions()
    {
        var recette = new RecetteDto
        {
            TempsPreparation = 30,
            TempsCuisson = 45,
            NombrePortions = 8,
            Difficulte = Difficulte.Facile
        };

        Assert.Equal("75 min · 8 portions · Facile", MetaRecette.Resume(recette));
    }

    [Fact]
    public void Resume_SansTempsEtUnePortion_OmetLaDureeEtMetAuSingulier()
    {
        var recette = new RecetteDto { NombrePortions = 1, Difficulte = Difficulte.Difficile };

        Assert.Equal("1 portion · Difficile", MetaRecette.Resume(recette));
    }

    [Fact]
    public void Rubrique_PrendLaPremiereCategorieSinonLeTypeDeCuisine()
    {
        var avecCategorie = new RecetteDto
        {
            TypeCuisine = "Québécoise",
            Categories = { new CategorieDto { Nom = "Dessert" }, new CategorieDto { Nom = "Accompagnement" } }
        };
        var sansCategorie = new RecetteDto { TypeCuisine = "Québécoise" };
        var sansRien = new RecetteDto();

        Assert.Equal("Dessert", MetaRecette.Rubrique(avecCategorie));
        Assert.Equal("Québécoise", MetaRecette.Rubrique(sansCategorie));
        Assert.Null(MetaRecette.Rubrique(sansRien));
    }

    [Theory]
    [InlineData(2, UniteIngredient.Livres, "2 lbs")]
    [InlineData(1, UniteIngredient.Pincee, "1 pincée")]
    [InlineData(125, UniteIngredient.Millilitres, "125 ml")]
    [InlineData(6, UniteIngredient.Unite, "6")]
    [InlineData(0, UniteIngredient.AuGout, "au goût")]
    public void Quantite_AfficheLaQuantiteEtLUnite(decimal quantite, UniteIngredient unite, string attendu)
    {
        Assert.Equal(attendu, MetaRecette.Quantite(quantite, unite));
    }

    [Theory]
    [InlineData("tarte aux pommes", "T")]
    [InlineData("  érable", "É")]
    [InlineData("", "?")]
    [InlineData(null, "?")]
    public void Initiale_RetourneLaPremiereLettreEnMajuscule(string? titre, string attendu)
    {
        Assert.Equal(attendu, MetaRecette.Initiale(titre));
    }
}
