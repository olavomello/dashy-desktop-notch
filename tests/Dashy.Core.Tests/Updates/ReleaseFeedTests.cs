using System.Text.Json;
using Dashy.Core.Updates;

namespace Dashy.Core.Tests.Updates;

public sealed class ReleaseFeedTests
{
    private const string FileName = "Dashy-Windows-Setup.exe";
    private static readonly string Digest = new('a', 64);
    private static readonly Version Current = new(0, 2, 0, 0);

    [Fact]
    public void Finds_the_newest_one_whatever_the_order()
    {
        var found = Find(Entry("v0.3.0"), Entry("v0.10.0"), Entry("v0.2.0"));

        Assert.Equal(new Version(0, 10, 0), found!.Version);
        Assert.Equal($"https://github.com/{ReleaseFeed.Repository}/releases/download/v0.10.0/{FileName}", found.File.AbsoluteUri);
        Assert.Equal((10, Digest), (found.Size, found.Sha256));
    }

    [Theory]
    [InlineData("v0.2.0")]
    [InlineData("v0.1.9")]
    [InlineData("v0.3.0-beta")]
    [InlineData("0.3.0")]
    [InlineData("v0.3")]
    [InlineData("v9999999.0.0")]
    public void Ignores_old_and_strange_versions(string tag) => Assert.Null(Find(Entry(tag)));

    [Fact]
    public void Ignores_files_that_cannot_be_trusted()
    {
        Assert.Null(Find(Entry("v0.3.0", isDraft: true)));
        Assert.Null(Find(Entry("v0.3.0", digest: null)));
        Assert.Null(Find(Entry("v0.3.0", digest: "md5:" + Digest)));
        Assert.Null(Find(Entry("v0.3.0", size: ReleaseFeed.MaxFileBytes + 1)));
        Assert.Null(Find(Entry("v0.3.0", name: "Other.exe")));
        Assert.Null(Find(Entry("v0.3.0", address: "https://example.com/" + FileName)));
        Assert.Null(Find(Entry("v0.3.0", address: "http://github.com/" + ReleaseFeed.Repository + "/releases/download/v0.3.0/" + FileName)));
        Assert.Null(Find(new { tag_name = "v0.3.0" }));
    }

    [Fact]
    public void Refuses_what_is_not_a_list() =>
        Assert.Throws<JsonException>(() => ReleaseFeed.FindNewer("{}", Current, FileName));

    private static AppRelease? Find(params object[] entries) => ReleaseFeed.FindNewer(JsonSerializer.Serialize(entries), Current, FileName);

    private static object Entry(string tag, bool isDraft = false, string name = FileName, long size = 10, string? digest = "", string? address = null) => new
    {
        tag_name = tag,
        draft = isDraft,
        assets = new[]
        {
            new
            {
                name,
                size,
                digest = digest?.Length == 0 ? "sha256:" + Digest : digest,
                browser_download_url = address ?? $"https://github.com/{ReleaseFeed.Repository}/releases/download/{tag}/{name}",
            },
        },
    };
}
