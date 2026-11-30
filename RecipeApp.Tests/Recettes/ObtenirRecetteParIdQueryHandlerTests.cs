using NSubstitute;
using RecipeApp.Application.Interfaces;
using RecipeApp.Application.Recettes.Queries.ObtenirRecetteParId;
using RecipeApp.Domain.Enums;
using RecipeApp.Domain.Interfaces;
using RecipeApp.Tests.Utilitaires;

namespace RecipeApp.Tests.Recettes;

public class ObtenirRecetteParIdQueryHandlerTests
{
    private readonly IRecetteRepository _recettes = Substitute.For<IRecetteRepository>();
    private readonly IServiceUtilisateurs _utilisateurs = Substitute.For<IServiceUtilisateurs>();
    private readonly ObtenirRecetteParIdQueryHandler _handler;

    public ObtenirRecetteParIdQueryHandlerTests()
    {
        _utilisateurs.ObtenirNomAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns("Julien");
        _handler = new ObtenirRecetteParIdQueryHandler(_recettes, _utilisateurs);
    }

    [Fact]
    public async Task Handle_QuandLaRecetteEstPublique_RetourneLaRecettePourToutLeMonde()
    {
        var recette = FabriquesTests.CreerRecette(visibilite: Visibilite.Publique, titre: "Publique");
        _recettes.ObtenirParIdAsync(recette.Id, Arg.Any<CancellationToken>()).Returns(recette);

        var resultat = await _handler.Handle(new ObtenirRecetteParIdQuery(recette.Id, UtilisateurConnecteId: null), CancellationToken.None);

        Assert.NotNull(resultat);
        Assert.Equal("Publique", resultat.Titre);
        Assert.Equal("Julien", resultat.NomAuteur);
    }

    [Fact]
    public async Task Handle_QuandLaRecetteEstPrivee_RetourneLaRecetteASonAuteur()
    {
        var auteurId = Guid.NewGuid();
        var recette = FabriquesTests.CreerRecette(auteurId: auteurId, visibilite: Visibilite.Privee);
        _recettes.ObtenirParIdAsync(recette.Id, Arg.Any<CancellationToken>()).Returns(recette);

        var resultat = await _handler.Handle(new ObtenirRecetteParIdQuery(recette.Id, auteurId), CancellationToken.None);

        Assert.NotNull(resultat);
        Assert.Equal(recette.Id, resultat.Id);
    }

    [Fact]
    public async Task Handle_QuandLaRecetteEstPrivee_RefuseUnAutreUtilisateur()
    {
        var recette = FabriquesTests.CreerRecette(auteurId: Guid.NewGuid(), visibilite: Visibilite.Privee);
        _recettes.ObtenirParIdAsync(recette.Id, Arg.Any<CancellationToken>()).Returns(recette);

        var resultat = await _handler.Handle(new ObtenirRecetteParIdQuery(recette.Id, Guid.NewGuid()), CancellationToken.None);

        Assert.Null(resultat);
    }

    [Fact]
    public async Task Handle_QuandLaRecetteEstPartagee_RetourneLaRecetteAUnInvite()
    {
        var inviteId = Guid.NewGuid();
        var recette = FabriquesTests.CreerRecette(
            auteurId: Guid.NewGuid(),
            visibilite: Visibilite.Partagee,
            invités: [inviteId]);
        _recettes.ObtenirParIdAsync(recette.Id, Arg.Any<CancellationToken>()).Returns(recette);

        var resultat = await _handler.Handle(new ObtenirRecetteParIdQuery(recette.Id, inviteId), CancellationToken.None);

        Assert.NotNull(resultat);
    }

    [Fact]
    public async Task Handle_QuandLaRecetteEstPartagee_RefuseUnUtilisateurNonInvite()
    {
        var recette = FabriquesTests.CreerRecette(
            auteurId: Guid.NewGuid(),
            visibilite: Visibilite.Partagee,
            invités: [Guid.NewGuid()]);
        _recettes.ObtenirParIdAsync(recette.Id, Arg.Any<CancellationToken>()).Returns(recette);

        var resultat = await _handler.Handle(new ObtenirRecetteParIdQuery(recette.Id, Guid.NewGuid()), CancellationToken.None);

        Assert.Null(resultat);
    }

    [Fact]
    public async Task Handle_QuandLaRecetteEstIntrouvable_RetourneNull()
    {
        var id = Guid.NewGuid();
        _recettes.ObtenirParIdAsync(id, Arg.Any<CancellationToken>()).Returns((RecipeApp.Domain.Entities.Recette?)null);

        var resultat = await _handler.Handle(new ObtenirRecetteParIdQuery(id, Guid.NewGuid()), CancellationToken.None);

        Assert.Null(resultat);
    }
}
