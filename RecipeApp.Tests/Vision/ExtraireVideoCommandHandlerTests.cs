using NSubstitute;
using RecipeApp.Application.DTOs;
using RecipeApp.Application.Interfaces;
using RecipeApp.Application.Vision.Commands.ExtraireVideo;

namespace RecipeApp.Tests.Vision;

public class ExtraireVideoCommandHandlerTests
{
    [Fact]
    public async Task Handle_QuandUneUrlYoutubeEstFournie_PasseParLeServiceYoutube()
    {
        var service = Substitute.For<IServiceVisionVideo>();
        service.ExtraireRecetteDeUrlYoutubeAsync("https://youtu.be/abc", Arg.Any<CancellationToken>())
            .Returns(new RecetteExtraiteDto { Titre = "Depuis YouTube" });
        var handler = new ExtraireVideoCommandHandler(service);

        var resultat = await handler.Handle(new ExtraireVideoCommand { UrlYoutube = "https://youtu.be/abc" }, CancellationToken.None);

        Assert.Equal("Depuis YouTube", resultat.Titre);
        await service.DidNotReceive().ExtraireRecetteDeFichierAsync(
            Arg.Any<Stream>(), Arg.Any<string>(), Arg.Any<long>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_QuandUnFichierEstFourni_PasseParLeServiceFichier()
    {
        var service = Substitute.For<IServiceVisionVideo>();
        await using var flux = new MemoryStream(new byte[] { 1, 2, 3 });
        service.ExtraireRecetteDeFichierAsync(flux, "video/mp4", 3, Arg.Any<CancellationToken>())
            .Returns(new RecetteExtraiteDto { Titre = "Depuis un fichier" });
        var handler = new ExtraireVideoCommandHandler(service);

        var resultat = await handler.Handle(new ExtraireVideoCommand
        {
            Flux = flux,
            TypeMime = "video/mp4",
            TailleOctets = 3
        }, CancellationToken.None);

        Assert.Equal("Depuis un fichier", resultat.Titre);
        await service.DidNotReceive().ExtraireRecetteDeUrlYoutubeAsync(Arg.Any<string>(), Arg.Any<CancellationToken>());
    }
}
