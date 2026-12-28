using System.IO;
using System.Resources;
using System.Windows.Media.Imaging;
using Dashy.App.Panel;
using Dashy.Core.Notch;

namespace Dashy.App.Tests.Panel;

public sealed class MascotViewTests
{
    [Fact]
    public void Has_an_image_for_every_mood()
    {
        using var stream = typeof(MascotView).Assembly.GetManifestResourceStream("Dashy.g.resources")!;
        using var reader = new ResourceReader(stream);
        var files = reader.Cast<System.Collections.DictionaryEntry>().Select(e => (string)e.Key).ToHashSet();

        Assert.All(Enum.GetValues<MascotMood>(), mood => Assert.Contains($"assets/mascot/01/{mood}.png".ToLowerInvariant(), files));
    }

    [Fact]
    public void The_films_have_the_frames_they_say()
    {
        using var stream = typeof(MascotView).Assembly.GetManifestResourceStream("Dashy.g.resources")!;
        using var reader = new ResourceReader(stream);
        var files = reader.Cast<System.Collections.DictionaryEntry>().ToDictionary(e => (string)e.Key, e => e.Value);

        Assert.All([MascotFilm.Transition, MascotFilm.Angry], film =>
        {
            var image = BitmapFrame.Create((Stream)files[$"assets/mascot/01/{film.Name}.png".ToLowerInvariant()]!);
            Assert.Equal((film.Columns * film.FrameWidth, film.Rows * film.FrameHeight), (image.PixelWidth, image.PixelHeight));
        });
    }
}
