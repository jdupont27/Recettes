using System.Net;
using NSubstitute;
using RecipeApp.Application.Common.Import;
using RecipeApp.Application.DTOs;
using RecipeApp.Application.Exceptions;
using RecipeApp.Application.Import.Commands.ImporterDepuisUrl;
using RecipeApp.Application.Interfaces;
using RecipeApp.Domain.Enums;
using RecipeApp.Infrastructure.Services;

namespace RecipeApp.Tests.Import;

public class AnalyseurJsonLdRecetteTests
{
    private const string PageAvecGraph = """
        <html><head>
        <script type="application/ld+json">{"@context":"https://schema.org","@type":"WebSite","name":"Site"}</script>
        <script type="application/ld+json">
        {"@context":"https://schema.org","@graph":[
          {"@type":"Organization","name":"Blogue"},
          {"@type":["Recipe","NewsArticle"],
           "name":"Tarte aux pommes &amp; cannelle",
           "description":"<p>Une tarte <b>classique</b>.</p>",
           "recipeYield":["8","8 portions"],
           "prepTime":"PT30M","totalTime":"PT1H15M",
           "recipeCuisine":"Québécoise",
           "recipeIngredient":["2 tasses de farine","½ tasse de beurre","6 pommes"],
           "recipeInstructions":[
             {"@type":"HowToSection","name":"Pâte","itemListElement":[
                {"@type":"HowToStep","text":"Mélanger la farine et le beurre."}]},
             {"@type":"HowToStep","text":"Cuire 45 minutes à 375 °F."}
           ]}
        ]}
        </script></head><body></body></html>
        """;

    [Fact]
    public void Extraire_LitUneRecetteDansUnGraph()
    {
        var recette = AnalyseurJsonLdRecette.Extraire(PageAvecGraph);

        Assert.NotNull(recette);
        Assert.Equal("Tarte aux pommes & cannelle", recette!.Titre);
        Assert.Equal("Une tarte classique.", recette.Description);
        Assert.Equal(8, recette.NombrePortions);
        Assert.Equal(30, recette.TempsPreparation);
        Assert.Equal(45, recette.TempsCuisson);
        Assert.Equal("Québécoise", recette.TypeCuisine);
        Assert.Equal(3, recette.Ingredients.Count);
        Assert.Equal(UniteIngredient.Tasse, recette.Ingredients[1].Unite);
        Assert.Equal(0.5m, recette.Ingredients[1].Quantite);
        Assert.Equal(new[] { "Mélanger la farine et le beurre.", "Cuire 45 minutes à 375 °F." }, recette.Etapes.Select(e => e.Description).ToArray());
    }

    [Fact]
    public void Extraire_InstructionsEnTexteSimple()
    {
        const string page = """
            <script type="application/ld+json">{"@type":"Recipe","name":"Soupe","recipeIngredient":["1 L de bouillon"],
            "recipeInstructions":"Chauffer le bouillon.<br>Servir chaud."}</script>
            """;

        var recette = AnalyseurJsonLdRecette.Extraire(page);

        Assert.Equal(2, recette!.Etapes.Count);
        Assert.Equal(4, recette.NombrePortions);
    }

    [Fact]
    public void Extraire_PageSansRecette_RetourneNull()
        => Assert.Null(AnalyseurJsonLdRecette.Extraire("<html><script type=\"application/ld+json\">{oops</script></html>"));

    [Theory]
    [InlineData("127.0.0.1", false)]
    [InlineData("10.1.2.3", false)]
    [InlineData("172.20.0.1", false)]
    [InlineData("192.168.1.10", false)]
    [InlineData("169.254.169.254", false)]
    [InlineData("100.64.0.1", false)]
    [InlineData("::1", false)]
    [InlineData("fdaa:0:1::3", false)]
    [InlineData("fe80::1", false)]
    [InlineData("::ffff:10.0.0.1", false)]
    [InlineData("142.250.72.14", true)]
    [InlineData("2607:f8b0:4020:800::200e", true)]
    public void ConnexionPublique_RefuseLesAdressesInternes(string adresse, bool publique)
        => Assert.Equal(publique, ConnexionPublique.EstPublique(IPAddress.Parse(adresse)));

    [Theory]
    [InlineData("pas une url")]
    [InlineData("ftp://exemple.com/recette")]
    [InlineData("https://www.youtube.com/watch?v=abc")]
    public async Task Handler_RefuseLesAdressesInvalides(string url)
    {
        var service = Substitute.For<IServiceImportUrl>();
        var handler = new ImporterDepuisUrlCommandHandler(service);

        await Assert.ThrowsAsync<ImportUrlException>(() => handler.Handle(new ImporterDepuisUrlCommand(url), CancellationToken.None));
        await service.DidNotReceiveWithAnyArgs().ImporterAsync(default!, default);
    }

    [Fact]
    public async Task Handler_AjouteLaSourceALaDescription()
    {
        var service = Substitute.For<IServiceImportUrl>();
        service.ImporterAsync(Arg.Any<Uri>(), Arg.Any<CancellationToken>())
            .Returns(new RecetteExtraiteDto { Titre = "Soupe", Description = "Réconfortante." });
        var handler = new ImporterDepuisUrlCommandHandler(service);

        var recette = await handler.Handle(new ImporterDepuisUrlCommand("https://exemple.com/soupe"), CancellationToken.None);

        Assert.Equal("Réconfortante.\n\nSource : https://exemple.com/soupe", recette.Description);
    }
}
