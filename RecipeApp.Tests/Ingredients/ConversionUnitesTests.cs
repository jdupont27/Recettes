using RecipeApp.Application.Common.Ingredients;
using RecipeApp.Domain.Enums;

namespace RecipeApp.Tests.Ingredients;

public class ConversionUnitesTests
{
    [Fact]
    public void Tasse_VersMetrique_DonneDesMillilitres()
        => Assert.Equal((500m, UniteIngredient.Millilitres), ConversionUnites.Convertir(2, UniteIngredient.Tasse, SystemeUnites.Metrique));

    [Fact]
    public void GrandVolume_VersMetrique_DonneDesLitres()
        => Assert.Equal((1.25m, UniteIngredient.Litres), ConversionUnites.Convertir(5, UniteIngredient.Tasse, SystemeUnites.Metrique));

    [Fact]
    public void Millilitres_VersImperial_DonneDesTasses()
        => Assert.Equal((1m, UniteIngredient.Tasse), ConversionUnites.Convertir(250, UniteIngredient.Millilitres, SystemeUnites.Imperial));

    [Fact]
    public void PetitVolume_VersImperial_DonneDesCuilleres()
    {
        Assert.Equal((2m, UniteIngredient.CuillereSoupe), ConversionUnites.Convertir(30, UniteIngredient.Millilitres, SystemeUnites.Imperial));
        Assert.Equal((1m, UniteIngredient.CuillereThe), ConversionUnites.Convertir(5, UniteIngredient.Millilitres, SystemeUnites.Imperial));
    }

    [Fact]
    public void Grammes_VersImperial_DonneDesOncesOuDesLivres()
    {
        var (onces, uniteOnces) = ConversionUnites.Convertir(100, UniteIngredient.Grammes, SystemeUnites.Imperial);
        Assert.Equal(UniteIngredient.Onces, uniteOnces);
        Assert.Equal(3.53m, Math.Round(onces, 2));

        var (livres, uniteLivres) = ConversionUnites.Convertir(1, UniteIngredient.Kilogrammes, SystemeUnites.Imperial);
        Assert.Equal(UniteIngredient.Livres, uniteLivres);
        Assert.Equal(2.2m, Math.Round(livres, 1));
    }

    [Fact]
    public void Livres_VersMetrique_DonneDesGrammes()
    {
        var (grammes, unite) = ConversionUnites.Convertir(1, UniteIngredient.Livres, SystemeUnites.Metrique);
        Assert.Equal(UniteIngredient.Grammes, unite);
        Assert.Equal(454m, Math.Round(grammes));
    }

    [Theory]
    [InlineData(UniteIngredient.CuillereSoupe)]
    [InlineData(UniteIngredient.Pincee)]
    [InlineData(UniteIngredient.Unite)]
    [InlineData(UniteIngredient.AuGout)]
    public void UnitesNeutres_NeSontPasConverties(UniteIngredient unite)
        => Assert.Equal((2m, unite), ConversionUnites.Convertir(2, unite, SystemeUnites.Metrique));

    [Fact]
    public void Original_NeChangeRien()
        => Assert.Equal((3m, UniteIngredient.Onces), ConversionUnites.Convertir(3, UniteIngredient.Onces, SystemeUnites.Original));
}
