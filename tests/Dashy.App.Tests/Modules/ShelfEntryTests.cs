using System.IO;
using Dashy.App.Modules;
using Dashy.Core.Shelf;

namespace Dashy.App.Tests.Modules;

public class ShelfEntryTests
{
    [Theory]
    [InlineData(@"C:\pasta\nota.txt", "nota.txt")]
    [InlineData(@"C:\pasta\", "pasta")]
    [InlineData(@"C:\", @"C:\")]
    public void Shows_a_short_name(string path, string expected) =>
        Assert.Equal(expected, new ShelfEntry(new ShelfItem(Guid.NewGuid(), path), PathDetails.Unknown).Name);

    [Fact]
    public void Tells_files_folders_and_missing_apart()
    {
        var folder = Directory.CreateTempSubdirectory("dashy-tests-").FullName;
        try
        {
            var file = Path.Combine(folder, "a.txt");
            Assert.Equal(PathKind.Missing, PathDetails.Read(file).Kind);
            File.WriteAllText(file, "");
            Assert.Equal(PathKind.File, PathDetails.Read(file).Kind);
            Assert.Equal(PathKind.Folder, PathDetails.Read(folder).Kind);
            Assert.NotNull(PathDetails.Read(file).Icon);
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }
}
