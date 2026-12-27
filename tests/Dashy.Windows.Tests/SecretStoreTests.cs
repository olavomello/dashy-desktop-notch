using System.Text;

namespace Dashy.Windows.Tests;

public sealed class SecretStoreTests : IDisposable
{
    private const string Secret = "https://exemplo.com/private-abc/basic.ics";
    private readonly string _folder = Directory.CreateTempSubdirectory("dashy-tests-").FullName;
    private readonly SecretStore _store;

    public SecretStoreTests() => _store = new SecretStore(FilePath, "teste");

    private string FilePath => Path.Combine(_folder, "app", "calendar.dat");

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    [Fact]
    public void Keeps_the_secret_unreadable_on_disk()
    {
        _store.Save(Secret);

        Assert.Equal(Secret, _store.Load());
        Assert.DoesNotContain("private-abc", Encoding.UTF8.GetString(File.ReadAllBytes(FilePath)));
        Assert.Single(Directory.GetFiles(Path.GetDirectoryName(FilePath)!));
    }

    [Fact]
    public void Is_empty_when_missing_removed_or_damaged()
    {
        Assert.Null(_store.Load());

        _store.Save(Secret);
        File.WriteAllText(FilePath, "damaged");
        Assert.Null(_store.Load());

        _store.Save(null);
        Assert.False(File.Exists(FilePath));
    }

    [Fact]
    public void One_purpose_cannot_read_another()
    {
        _store.Save(Secret);

        Assert.Null(new SecretStore(FilePath, "outro").Load());
    }
}
