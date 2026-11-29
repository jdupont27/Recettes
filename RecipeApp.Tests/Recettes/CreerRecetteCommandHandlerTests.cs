using NSubstitute;
using RecipeApp.Application.DTOs;
using RecipeApp.Application.Interfaces;
using RecipeApp.Application.Recettes.Commands.CreerRecette;
using RecipeApp.Domain.Entities;
using RecipeApp.Domain.Enums;
using RecipeApp.Domain.Interfaces;
using RecipeApp.Tests.Utilitaires;

namespace RecipeApp.Tests.Recettes;

public class CreerRecetteCommandHandlerTests
{
    [Fact]
    public async Task Handle_QuandLesDonneesSontValides_EnregistreEtRetourneLaRecette()
    {
        var recettes = Substitute.For<IRecetteRepository>();
        Recette? enregistree = null;
        recettes.AjouterAsync(Arg.Any<Recette>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                enregistree = call.Arg<Recette>();
                return enregistree;
            });

        var unites = FabriquesTests.CreerUnitesDeTravail(recettes);
        var fichiers = Substitute.For<IServiceFichiers>();
        var handler = new CreerRecetteCommandHandler(unites, fichiers);
        var auteurId = Guid.NewGuid();

        var resultat = await handler.Handle(new CreerRecetteCommand
        {
            Titre = "Soupe à l'oignon",
            Description = "Classique",
            TempsPreparation = 15,
            TempsCuisson = 45,
            NombrePortions = 4,
            Difficulte = Difficulte.Moyen,
            TypeCuisine = "Française",
            Visibilite = Visibilite.Publique,
            AuteurId = auteurId,
            Ingredients = [new IngredientDto { Nom = "Oignons", Quantite = 4, Unite = UniteIngredient.Unite, Ordre = 1 }],
            Etapes = [new EtapeDto { NumeroEtape = 1, Description = "Émincer les oignons." }]
        }, CancellationToken.None);

        Assert.Equal("Soupe à l'oignon", resultat.Titre);
        Assert.Equal(auteurId, resultat.AuteurId);
        Assert.Null(resultat.LienSecret);
        Assert.Single(resultat.Ingredients);
        Assert.Single(resultat.Etapes);
        Assert.NotNull(enregistree);
        await recettes.Received(1).AjouterAsync(Arg.Any<Recette>(), Arg.Any<CancellationToken>());
        await unites.Received(1).SauvegarderAsync(Arg.Any<CancellationToken>());
        await fichiers.DidNotReceive().SauvegarderImageAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_QuandLaRecetteEstPartagee_GenereUnLienSecret()
    {
        var recettes = Substitute.For<IRecetteRepository>();
        recettes.AjouterAsync(Arg.Any<Recette>(), Arg.Any<CancellationToken>())
            .Returns(call => call.Arg<Recette>());
        var handler = new CreerRecetteCommandHandler(
            FabriquesTests.CreerUnitesDeTravail(recettes),
            Substitute.For<IServiceFichiers>());

        var resultat = await handler.Handle(new CreerRecetteCommand
        {
            Titre = "Recette partagée",
            Visibilite = Visibilite.Partagee,
            AuteurId = Guid.NewGuid(),
            NombrePortions = 2
        }, CancellationToken.None);

        Assert.False(string.IsNullOrEmpty(resultat.LienSecret));
    }
}
