using RecipeApp.Application.Common.Etapes;

namespace RecipeApp.Tests.Etapes;

public class DetectionDureesTests
{
    [Theory]
    [InlineData("Cuire au four 25 minutes.", 25 * 60)]
    [InlineData("Laisser mijoter 10 min à feu doux.", 10 * 60)]
    [InlineData("Cuire 20 à 25 minutes, jusqu'à ce que doré.", 20 * 60)]
    [InlineData("Laisser reposer 1 h 30 au frigo.", 90 * 60)]
    [InlineData("Cuire 1h15.", 75 * 60)]
    [InlineData("Faire lever 2 heures.", 120 * 60)]
    [InlineData("Fouetter 30 secondes.", 30)]
    [InlineData("Bake for 12-15 minutes.", 12 * 60)]
    public void Trouver_RepereLaDuree(string texte, int secondesAttendues)
    {
        var durees = DetectionDurees.Trouver(texte);

        Assert.Single(durees);
        Assert.Equal(TimeSpan.FromSeconds(secondesAttendues), durees[0].Duree);
    }

    [Theory]
    [InlineData("Ajouter 250 g de farine et 2 tasses de lait.")]
    [InlineData("Préchauffer le four à 350 °F.")]
    [InlineData("Ajouter 3 sachets de levure.")]
    [InlineData("")]
    public void Trouver_IgnoreLesQuantitesQuiNeSontPasDesDurees(string texte)
        => Assert.Empty(DetectionDurees.Trouver(texte));

    [Fact]
    public void Trouver_PlusieursDureesDistinctes()
    {
        var durees = DetectionDurees.Trouver("Saisir 5 minutes, puis cuire 40 minutes au four.");

        Assert.Equal(2, durees.Count);
        Assert.Equal(TimeSpan.FromMinutes(5), durees[0].Duree);
        Assert.Equal(TimeSpan.FromMinutes(40), durees[1].Duree);
    }

    [Theory]
    [InlineData(25 * 60, "25:00")]
    [InlineData(45, "0:45")]
    [InlineData(3900, "1:05:00")]
    public void Formater_AfficheLaDuree(int secondes, string attendu)
        => Assert.Equal(attendu, DetectionDurees.Formater(TimeSpan.FromSeconds(secondes)));
}
