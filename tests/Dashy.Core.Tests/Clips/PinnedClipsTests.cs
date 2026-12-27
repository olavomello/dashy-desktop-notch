using Dashy.Core.Clips;
using Dashy.Core.Platform;

namespace Dashy.Core.Tests.Clips;

public class PinnedClipsTests
{
    private readonly MemoryStore _store = new();

    [Fact]
    public void Keeps_only_pinned_texts()
    {
        var pinned = Clip.FromText("https://example.com", DateTimeOffset.UnixEpoch) with { IsPinned = true };
        var image = Clip.FromImage(new byte[] { 1 }, DateTimeOffset.UnixEpoch) with { IsPinned = true };
        new PinnedClips(_store).Save([pinned, image, Clip.FromText("private", DateTimeOffset.UnixEpoch)]);

        var loaded = Assert.Single(new PinnedClips(_store).Load());

        Assert.Equal(pinned with { Id = loaded.Id }, loaded);
        Assert.DoesNotContain("private", _store.Value, StringComparison.Ordinal);
    }

    [Fact]
    public void Saves_only_when_the_pinned_ones_change()
    {
        var pins = new PinnedClips(_store);
        pins.Load();
        pins.Save([Clip.FromText("a", DateTimeOffset.UnixEpoch)]);
        Assert.Equal(0, _store.Saves);

        var pinned = Clip.FromText("a", DateTimeOffset.UnixEpoch) with { IsPinned = true };
        pins.Save([pinned]);
        pins.Save([pinned]);
        Assert.Equal(1, _store.Saves);

        pins.Save([]);
        Assert.Null(_store.Value);
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("null")]
    [InlineData("[null]")]
    [InlineData("""[{"Kind":3,"Text":"x"},{"Kind":99,"Text":"x"},{"Kind":0,"Text":null}]""")]
    public void Ignores_what_it_cannot_use(string content)
    {
        _store.Value = content;

        Assert.Empty(new PinnedClips(_store).Load());
    }

    private sealed class MemoryStore : ISecretStore
    {
        public string? Value { get; set; }

        public int Saves { get; private set; }

        public string? Load() => Value;

        public void Save(string? secret) => (Value, Saves) = (secret, Saves + 1);
    }
}
