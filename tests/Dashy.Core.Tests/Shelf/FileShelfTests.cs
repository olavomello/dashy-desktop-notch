using Dashy.Core.Shelf;

namespace Dashy.Core.Tests.Shelf;

public class FileShelfTests
{
    private readonly FileShelf _shelf = new(new ShelfData());

    private IEnumerable<string> Paths => _shelf.Data.Items.Select(i => i.Path);

    [Fact]
    public void Puts_the_newest_first()
    {
        _shelf.Add([At("a.txt")]);
        _shelf.Add([At("b.txt"), At("c.txt")]);

        Assert.Equal([At("b.txt"), At("c.txt"), At("a.txt")], Paths);
    }

    [Fact]
    public void Only_linux_tells_upper_from_lower_case()
    {
        _shelf.Add([At("a.txt"), At("A.TXT")]);

        Assert.Equal(OperatingSystem.IsLinux() ? 2 : 1, Paths.Count());
    }

    [Fact]
    public void Ignores_repeated_and_incomplete_paths()
    {
        var changes = 0;
        _shelf.Changed += (_, _) => changes++;
        _shelf.Add([At("a.txt"), At("a.txt"), "a.txt", ""]);
        _shelf.Add([At("a.txt")]);

        Assert.Equal([At("a.txt")], Paths);
        Assert.Equal(1, changes);
    }

    [Fact]
    public void The_oldest_leave_when_it_is_full()
    {
        for (var i = 0; i < FileShelf.MaxItems + 1; i++)
        {
            _shelf.Add([At($"{i}")]);
        }

        Assert.Equal(FileShelf.MaxItems, Paths.Count());
        Assert.DoesNotContain(At("0"), Paths);
    }

    [Fact]
    public void Removes_references_only()
    {
        var file = Path.GetTempFileName();
        try
        {
            _shelf.Add([file, At("b")]);
            _shelf.Remove(_shelf.Data.Items[0].Id);
            Assert.Equal([At("b")], Paths);

            _shelf.Clear();
            Assert.Empty(Paths);
            Assert.True(File.Exists(file));
        }
        finally
        {
            File.Delete(file);
        }
    }

    [Fact]
    public void Drops_unusable_entries()
    {
        var good = new ShelfItem(Guid.NewGuid(), At("a"));
        var data = new ShelfData { Items = [good, null!, new(Guid.NewGuid(), "a"), new(Guid.NewGuid(), null!), new(Guid.NewGuid(), At("A"))] };

        Assert.Equal([good], data.Sanitize().Items);
        Assert.Empty(new ShelfData { Items = null! }.Sanitize().Items);
    }

    private static string At(string name) => (OperatingSystem.IsWindows() ? @"C:\" : "/") + name;
}
