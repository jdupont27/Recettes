using NSubstitute;
using RecipeApp.Domain.Entities;
using RecipeApp.Domain.Enums;
using RecipeApp.Domain.Interfaces;

namespace RecipeApp.Tests.Utilitaires;

internal static class FabriquesTests
{
    public static IUnitesDeTravail CreerUnitesDeTravail(IRecetteRepository? recettes = null)
    {
        var unites = Substitute.For<IUnitesDeTravail>();
        unites.Recettes.Returns(recettes ?? Substitute.For<IRecetteRepository>());
        unites.SauvegarderAsync(Arg.Any<CancellationToken>()).Returns(1);
        unites.DisposeAsync().Returns(ValueTask.CompletedTask);
        return unites;
    }

    public static Recette CreerRecette(
        Guid? id = null,
        Guid? auteurId = null,
        Visibilite visibilite = Visibilite.Privee,
        string titre = "Tarte aux pommes",
        string? lienSecret = null,
        string? cheminImage = null,
        IEnumerable<Guid>? invités = null)
    {
        var recette = new Recette
        {
            Id = id ?? Guid.NewGuid(),
            Titre = titre,
            Description = "Une tarte classique",
            TempsPreparation = 20,
            TempsCuisson = 40,
            NombrePortions = 6,
            Difficulte = Difficulte.Facile,
            TypeCuisine = "Française",
            Visibilite = visibilite,
            DateCreation = DateTime.UtcNow,
            AuteurId = auteurId ?? Guid.NewGuid(),
            LienSecret = lienSecret,
            CheminImage = cheminImage
        };

        if (invités is not null)
        {
            foreach (var utilisateurId in invités)
            {
                recette.Partages.Add(new PartageRecette
                {
                    RecetteId = recette.Id,
                    UtilisateurId = utilisateurId,
                    DatePartage = DateTime.UtcNow
                });
            }
        }

        return recette;
    }
}
