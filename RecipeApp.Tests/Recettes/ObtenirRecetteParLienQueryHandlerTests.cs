using NSubstitute;
using RecipeApp.Application.Interfaces;
using RecipeApp.Application.Recettes.Queries.ObtenirRecetteParLien;
using RecipeApp.Domain.Enums;
using RecipeApp.Domain.Interfaces;
using RecipeApp.Tests.Utilitaires;

namespace RecipeApp.Tests.Recettes;

public class ObtenirRecetteParLienQueryHandlerTests
{
    [Fact]
    public async Task Handle_QuandLeLienExiste_RetourneLaRecette()
    {
        var recette = FabriquesTests.CreerRecette(visibilite: Visibilite.Partagee, lienSecret: "jetonsecret", titre: "Par lien");
        var recettes = Substitute.For<IRecetteRepository>();
        recettes.ObtenirParLienSecretAsync("jetonsecret", Arg.Any<CancellationToken>()).Returns(recette);
        var utilisateurs = Substitute.For<IServiceUtilisateurs>();
        utilisateurs.ObtenirNomAsync(recette.AuteurId, Arg.Any<CancellationToken>()).Returns("Marie");
        var handler = new ObtenirRecetteParLienQueryHandler(recettes, utilisateurs);

        var resultat = await handler.Handle(new ObtenirRecetteParLienQuery("jetonsecret"), CancellationToken.None);

        Assert.NotNull(resultat);
        Assert.Equal("Par lien", resultat.Titre);
        Assert.Equal("Marie", resultat.NomAuteur);
        Assert.Equal("jetonsecret", resultat.LienSecret);
    }

    [Fact]
    public async Task Handle_QuandLeLienEstInconnu_RetourneNull()
    {
        var recettes = Substitute.For<IRecetteRepository>();
        recettes.ObtenirParLienSecretAsync("inconnu", Arg.Any<CancellationToken>()).Returns((RecipeApp.Domain.Entities.Recette?)null);
        var handler = new ObtenirRecetteParLienQueryHandler(recettes, Substitute.For<IServiceUtilisateurs>());

        var resultat = await handler.Handle(new ObtenirRecetteParLienQuery("inconnu"), CancellationToken.None);

        Assert.Null(resultat);
    }
}
