using System.Buffers.Binary;
using System.IO;
using System.Resources;
using Dashy.App.Modules;

namespace Dashy.App.Tests.Modules;

public sealed class DoneSoundTests
{
    private const int HeaderLength = 44;

    [Fact]
    public void Is_in_the_app_and_soft()
    {
        using var resources = typeof(FocusModule).Assembly.GetManifestResourceStream("Dashy.g.resources")!;
        using var reader = new ResourceReader(resources);
        var sound = (Stream)reader.Cast<System.Collections.DictionaryEntry>().Single(e => (string)e.Key == "assets/sounds/timerdone.wav").Value!;
        var bytes = new byte[sound.Length];
        sound.ReadExactly(bytes);

        var samples = Enumerable.Range(0, (bytes.Length - HeaderLength) / 2)
            .Select(i => Math.Abs((int)BinaryPrimitives.ReadInt16LittleEndian(bytes.AsSpan(HeaderLength + (i * 2)))))
            .ToList();

        Assert.InRange(samples.Max(), short.MaxValue / 10, short.MaxValue / 2);
        Assert.True(samples.Take(20).Max() < 500, "It must not start with a click.");
        Assert.True(samples.TakeLast(20).Max() < 500, "It must not end with a click.");
    }
}
