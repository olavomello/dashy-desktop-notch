using System.Resources;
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
}
