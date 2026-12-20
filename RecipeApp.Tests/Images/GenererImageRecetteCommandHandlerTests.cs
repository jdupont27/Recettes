using NSubstitute;
using RecipeApp.Application.DTOs;
using RecipeApp.Application.Images.Commands.GenererImageRecette;
using RecipeApp.Application.Interfaces;

namespace RecipeApp.Tests.Images;

public class GenererImageRecetteCommandHandlerTests
{
    [Fact]
    public async Task Handle_NettoieLesIngredientsEtRetourneLImage()
    {
        var service = Substitute.For<IServiceGenerationImage>();
        var image = new ImageGenereeDto { Base64 = "abcd", TypeMime = "image/png" };
        IReadOnlyList<string>? ingredientsRecus = null;
        service.GenererImageRecetteAsync(Arg.Any<string>(), Arg.Any<string?>(),
                Arg.Do<IReadOnlyList<string>>(i => ingredientsRecus = i), Arg.Any<CancellationToken>())
            .Returns(image);
        var handler = new GenererImageRecetteCommandHandler(service);

        var resultat = await handler.Handle(new GenererImageRecetteCommand
        {
            Titre = "  Tarte aux pommes ",
            Description = "   ",
            Ingredients = new() { "pommes", " ", "Farine", "farine", "beurre" }
        }, CancellationToken.None);

        Assert.Same(image, resultat);
        Assert.Equal(new[] { "pommes", "Farine", "beurre" }, ingredientsRecus);
        await service.Received(1).GenererImageRecetteAsync("Tarte aux pommes", null,
            Arg.Any<IReadOnlyList<string>>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_LimiteLeNombreDIngredients()
    {
        var service = Substitute.For<IServiceGenerationImage>();
        IReadOnlyList<string>? ingredientsRecus = null;
        service.GenererImageRecetteAsync(Arg.Any<string>(), Arg.Any<string?>(),
                Arg.Do<IReadOnlyList<string>>(i => ingredientsRecus = i), Arg.Any<CancellationToken>())
            .Returns(new ImageGenereeDto());
        var handler = new GenererImageRecetteCommandHandler(service);

        await handler.Handle(new GenererImageRecetteCommand
        {
            Titre = "Soupe",
            Ingredients = Enumerable.Range(1, 30).Select(i => $"ingredient {i}").ToList()
        }, CancellationToken.None);

        Assert.Equal(GenererImageRecetteCommandHandler.NombreMaxIngredients, ingredientsRecus!.Count);
    }

    [Fact]
    public void Validateur_RefuseUnTitreVide()
    {
        var resultat = new GenererImageRecetteCommandValidator().Validate(new GenererImageRecetteCommand { Titre = "" });

        Assert.False(resultat.IsValid);
    }
}
