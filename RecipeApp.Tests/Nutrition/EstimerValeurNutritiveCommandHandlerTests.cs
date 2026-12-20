using NSubstitute;
using RecipeApp.Application.Common.Nutrition;
using RecipeApp.Application.DTOs;
using RecipeApp.Application.Interfaces;
using RecipeApp.Application.Nutrition.Commands.EstimerValeurNutritive;
using RecipeApp.Domain.Entities;
using RecipeApp.Domain.Enums;
using RecipeApp.Domain.Interfaces;
using RecipeApp.Tests.Utilitaires;

namespace RecipeApp.Tests.Nutrition;

public class EstimerValeurNutritiveCommandHandlerTests
{
    private static Recette CreerRecetteAvecIngredients(Guid auteurId, Visibilite visibilite = Visibilite.Privee, bool afficher = true)
    {
        var recette = FabriquesTests.CreerRecette(auteurId: auteurId, visibilite: visibilite);
        recette.AfficherValeurNutritive = afficher;
        recette.Ingredients.Add(new Ingredient { Id = Guid.NewGuid(), RecetteId = recette.Id, Nom = "Farine", Quantite = 250, Unite = UniteIngredient.Grammes, Ordre = 1 });
        recette.Ingredients.Add(new Ingredient { Id = Guid.NewGuid(), RecetteId = recette.Id, Nom = "Pommes", Quantite = 4, Unite = UniteIngredient.Unite, Ordre = 2 });
        return recette;
    }

    private static (EstimerValeurNutritiveCommandHandler Handler, IUnitesDeTravail Unites, IServiceNutrition Service) Preparer(Recette? recette)
    {
        var recettes = Substitute.For<IRecetteRepository>();
        recettes.ObtenirParIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns(recette);
        var unites = FabriquesTests.CreerUnitesDeTravail(recettes);
        var service = Substitute.For<IServiceNutrition>();
        return (new EstimerValeurNutritiveCommandHandler(unites, service), unites, service);
    }

    [Fact]
    public async Task Handle_SansCache_AppelleLIAEtEnregistre()
    {
        var auteurId = Guid.NewGuid();
        var recette = CreerRecetteAvecIngredients(auteurId);
        var (handler, unites, service) = Preparer(recette);
        service.EstimerAsync(Arg.Any<string>(), Arg.Any<int>(), Arg.Any<IReadOnlyList<IngredientDto>>(), Arg.Any<CancellationToken>())
            .Returns(new ValeurNutritiveDto { Calories = 320, Proteines = 4.5m, Modele = "gemini-test" });

        var resultat = await handler.Handle(new EstimerValeurNutritiveCommand(recette.Id, auteurId), CancellationToken.None);

        Assert.NotNull(resultat);
        Assert.Equal(320m, resultat!.Calories);
        Assert.True(resultat.EstAJour);
        await unites.Received(1).AjouterValeurNutritiveAsync(
            Arg.Is<ValeurNutritive>(v => v.RecetteId == recette.Id && v.Calories == 320 && v.Empreinte == EmpreinteNutrition.Calculer(recette)),
            Arg.Any<CancellationToken>());
        await unites.Received(1).SauvegarderAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_AvecCacheAJour_NAppellePasLIA()
    {
        var auteurId = Guid.NewGuid();
        var recette = CreerRecetteAvecIngredients(auteurId);
        recette.ValeurNutritive = new ValeurNutritive
        {
            RecetteId = recette.Id,
            Calories = 210,
            Empreinte = EmpreinteNutrition.Calculer(recette),
            DateEstimation = DateTime.UtcNow
        };
        var (handler, unites, service) = Preparer(recette);

        var resultat = await handler.Handle(new EstimerValeurNutritiveCommand(recette.Id, auteurId), CancellationToken.None);

        Assert.Equal(210m, resultat!.Calories);
        await service.DidNotReceiveWithAnyArgs().EstimerAsync(default!, default, default!, default);
        await unites.DidNotReceive().SauvegarderAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_AvecCachePerime_RecalculeEtMetAJour()
    {
        var auteurId = Guid.NewGuid();
        var recette = CreerRecetteAvecIngredients(auteurId);
        var existante = new ValeurNutritive { RecetteId = recette.Id, Calories = 100, Empreinte = "ancienne", DateEstimation = DateTime.UtcNow.AddDays(-3) };
        recette.ValeurNutritive = existante;
        var (handler, unites, service) = Preparer(recette);
        service.EstimerAsync(Arg.Any<string>(), Arg.Any<int>(), Arg.Any<IReadOnlyList<IngredientDto>>(), Arg.Any<CancellationToken>())
            .Returns(new ValeurNutritiveDto { Calories = 400 });

        var resultat = await handler.Handle(new EstimerValeurNutritiveCommand(recette.Id, auteurId), CancellationToken.None);

        Assert.Equal(400m, resultat!.Calories);
        Assert.Equal(400m, existante.Calories);
        Assert.Equal(EmpreinteNutrition.Calculer(recette), existante.Empreinte);
        await unites.DidNotReceive().AjouterValeurNutritiveAsync(Arg.Any<ValeurNutritive>(), Arg.Any<CancellationToken>());
        await unites.Received(1).SauvegarderAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_QuandLIAEchoue_RetourneLAncienneValeurMarqueePerimee()
    {
        var auteurId = Guid.NewGuid();
        var recette = CreerRecetteAvecIngredients(auteurId);
        recette.ValeurNutritive = new ValeurNutritive { RecetteId = recette.Id, Calories = 100, Empreinte = "ancienne" };
        var (handler, unites, service) = Preparer(recette);
        service.EstimerAsync(Arg.Any<string>(), Arg.Any<int>(), Arg.Any<IReadOnlyList<IngredientDto>>(), Arg.Any<CancellationToken>())
            .Returns((ValeurNutritiveDto?)null);

        var resultat = await handler.Handle(new EstimerValeurNutritiveCommand(recette.Id, auteurId), CancellationToken.None);

        Assert.Equal(100m, resultat!.Calories);
        Assert.False(resultat.EstAJour);
        await unites.DidNotReceive().SauvegarderAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_QuandLOptionEstDesactivee_RetourneNullSansAppel()
    {
        var auteurId = Guid.NewGuid();
        var recette = CreerRecetteAvecIngredients(auteurId, afficher: false);
        var (handler, _, service) = Preparer(recette);

        var resultat = await handler.Handle(new EstimerValeurNutritiveCommand(recette.Id, auteurId), CancellationToken.None);

        Assert.Null(resultat);
        await service.DidNotReceiveWithAnyArgs().EstimerAsync(default!, default, default!, default);
    }

    [Fact]
    public async Task Handle_RecettePriveeDUnAutre_LeveUnauthorizedAccessException()
    {
        var recette = CreerRecetteAvecIngredients(Guid.NewGuid(), Visibilite.Privee);
        var (handler, _, _) = Preparer(recette);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            handler.Handle(new EstimerValeurNutritiveCommand(recette.Id, Guid.NewGuid()), CancellationToken.None));
    }

    [Fact]
    public async Task Handle_RecalculForceParUnNonAuteur_LeveUnauthorizedAccessException()
    {
        var recette = CreerRecetteAvecIngredients(Guid.NewGuid(), Visibilite.Publique);
        var (handler, _, _) = Preparer(recette);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            handler.Handle(new EstimerValeurNutritiveCommand(recette.Id, Guid.NewGuid(), Forcer: true), CancellationToken.None));
    }

    [Fact]
    public async Task Handle_VisiteurSansCache_NeDeclenchePasDeCalcul()
    {
        var recette = CreerRecetteAvecIngredients(Guid.NewGuid(), Visibilite.Publique);
        var (handler, unites, service) = Preparer(recette);

        var resultat = await handler.Handle(new EstimerValeurNutritiveCommand(recette.Id, null), CancellationToken.None);

        Assert.Null(resultat);
        await service.DidNotReceiveWithAnyArgs().EstimerAsync(default!, default, default!, default);
        await unites.DidNotReceive().SauvegarderAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_VisiteurAvecCache_ObtientLaValeurSansEcriture()
    {
        var recette = CreerRecetteAvecIngredients(Guid.NewGuid(), Visibilite.Publique);
        recette.ValeurNutritive = new ValeurNutritive
        {
            RecetteId = recette.Id,
            Calories = 150,
            Empreinte = EmpreinteNutrition.Calculer(recette)
        };
        var (handler, unites, service) = Preparer(recette);

        var resultat = await handler.Handle(new EstimerValeurNutritiveCommand(recette.Id, Guid.NewGuid()), CancellationToken.None);

        Assert.Equal(150m, resultat!.Calories);
        await service.DidNotReceiveWithAnyArgs().EstimerAsync(default!, default, default!, default);
        await unites.DidNotReceive().SauvegarderAsync(Arg.Any<CancellationToken>());
    }
}
