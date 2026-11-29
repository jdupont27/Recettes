using NSubstitute;
using RecipeApp.Application.DTOs;
using RecipeApp.Application.Interfaces;
using RecipeApp.Application.Vision.Commands.ExtraireIngredients;

namespace RecipeApp.Tests.Vision;

public class ExtraireIngredientsCommandHandlerTests
{
    [Fact]
    public async Task Handle_QuandLeServiceReussit_RetourneLaRecetteExtraite()
    {
        var service = Substitute.For<IServiceVision>();
        var extraite = new RecetteExtraiteDto { Titre = "Quiche" };
        var images = new List<ImageAnalyseeDto> { new() { TypeMime = "image/jpeg", Base64 = "abcd" } };
        service.ExtraireRecetteAsync(images, Arg.Any<CancellationToken>()).Returns(extraite);
        var handler = new ExtraireIngredientsCommandHandler(service);

        var resultat = await handler.Handle(new ExtraireIngredientsCommand { Images = images }, CancellationToken.None);

        Assert.Equal("Quiche", resultat.Titre);
        await service.Received(1).ExtraireRecetteAsync(images, Arg.Any<CancellationToken>());
    }
}
