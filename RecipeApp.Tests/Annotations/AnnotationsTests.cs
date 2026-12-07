using NSubstitute;
using RecipeApp.Application.Annotations.Commands;
using RecipeApp.Application.Annotations.Queries;
using RecipeApp.Domain.Entities;
using RecipeApp.Domain.Enums;
using RecipeApp.Domain.Interfaces;
using RecipeApp.Tests.Utilitaires;

namespace RecipeApp.Tests.Annotations;

public class AnnotationsTests
{
    private static IRecetteRepository Depot(Recette recette)
    {
        var recettes = Substitute.For<IRecetteRepository>();
        recettes.ObtenirParIdAsync(recette.Id, Arg.Any<CancellationToken>()).Returns(recette);
        return recettes;
    }

    [Fact]
    public async Task BasculerFavori_RecettePublique_BasculeEtRetourneLEtat()
    {
        var utilisateurId = Guid.NewGuid();
        var recette = FabriquesTests.CreerRecette(visibilite: Visibilite.Publique);
        var annotations = Substitute.For<IAnnotationsRepository>();
        annotations.BasculerFavoriAsync(utilisateurId, recette.Id, Arg.Any<CancellationToken>()).Returns(true);
        var handler = new BasculerFavoriCommandHandler(Depot(recette), annotations);

        var resultat = await handler.Handle(new BasculerFavoriCommand(recette.Id, utilisateurId), CancellationToken.None);

        Assert.True(resultat);
    }

    [Fact]
    public async Task BasculerFavori_RecettePriveeDUnAutre_EstRefuse()
    {
        var recette = FabriquesTests.CreerRecette(visibilite: Visibilite.Privee);
        var annotations = Substitute.For<IAnnotationsRepository>();
        var handler = new BasculerFavoriCommandHandler(Depot(recette), annotations);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            handler.Handle(new BasculerFavoriCommand(recette.Id, Guid.NewGuid()), CancellationToken.None));
        await annotations.DidNotReceiveWithAnyArgs().BasculerFavoriAsync(default, default, default);
    }

    [Fact]
    public async Task EnregistrerNote_NettoieLeTexteEtEnregistre()
    {
        var utilisateurId = Guid.NewGuid();
        var recette = FabriquesTests.CreerRecette(visibilite: Visibilite.Publique);
        var annotations = Substitute.For<IAnnotationsRepository>();
        var handler = new EnregistrerNotePersonnelleCommandHandler(Depot(recette), annotations);

        await handler.Handle(new EnregistrerNotePersonnelleCommand(recette.Id, utilisateurId, "  Moins de sucre  ", 4), CancellationToken.None);

        await annotations.Received(1).EnregistrerNoteAsync(
            Arg.Is<NotePersonnelle>(n => n.UtilisateurId == utilisateurId && n.Texte == "Moins de sucre" && n.Evaluation == 4),
            Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(6, false)]
    [InlineData(1, true)]
    [InlineData(5, true)]
    public void ValidateurNote_EvaluationEntre1Et5(int evaluation, bool valide)
    {
        var resultat = new EnregistrerNotePersonnelleCommandValidator()
            .Validate(new EnregistrerNotePersonnelleCommand(Guid.NewGuid(), Guid.NewGuid(), null, evaluation));
        Assert.Equal(valide, resultat.IsValid);
    }

    [Fact]
    public async Task ObtenirAnnotations_CombineFavoriEtNote()
    {
        var utilisateurId = Guid.NewGuid();
        var recetteId = Guid.NewGuid();
        var annotations = Substitute.For<IAnnotationsRepository>();
        annotations.EstFavoriAsync(utilisateurId, recetteId, Arg.Any<CancellationToken>()).Returns(true);
        annotations.ObtenirNoteAsync(utilisateurId, recetteId, Arg.Any<CancellationToken>())
            .Returns(new NotePersonnelle { Texte = "Parfait", Evaluation = 5 });

        var resultat = await new ObtenirAnnotationsQueryHandler(annotations)
            .Handle(new ObtenirAnnotationsQuery(recetteId, utilisateurId), CancellationToken.None);

        Assert.True(resultat.EstFavori);
        Assert.Equal("Parfait", resultat.Note);
        Assert.Equal(5, resultat.Evaluation);
    }
}
