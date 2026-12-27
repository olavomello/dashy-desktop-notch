using System.IO;
using Dashy.App.Hosting;
using Dashy.Core.Focus;
using Dashy.Core.Storage;

namespace Dashy.App.Tests.Hosting;

public sealed class DataFileTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("dashy-tests-").FullName;
    private readonly List<string> _warnings = [];
    private readonly DataFile<TaskData> _file;

    public DataFileTests()
    {
        var store = new JsonStore<TaskData>(DataPath, TimeProvider.System, d => d.Sanitize());
        _file = new DataFile<TaskData>(store, "Tarefas", new ErrorLog(Path.Combine(_folder, "dashy.log")), _warnings.Add);
    }

    private string DataPath => Path.Combine(_folder, "tasks.json");

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    [Fact]
    public void Says_nothing_on_the_first_run()
    {
        Assert.Empty(_file.Load().Items);
        Assert.Empty(_warnings);
    }

    [Fact]
    public void Warns_about_an_invalid_file()
    {
        File.WriteAllText(DataPath, "{ broken");
        _file.Load();

        Assert.Single(_warnings);
    }

    [Fact]
    public void Never_overwrites_a_file_it_could_not_read()
    {
        File.WriteAllText(DataPath, "good data");
        using (File.Open(DataPath, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
        {
            _file.Load();
        }

        _file.Save(new TaskData());

        Assert.Equal("good data", File.ReadAllText(DataPath));
        Assert.Single(_warnings);
    }

    [Fact]
    public void Warns_once_while_saving_keeps_failing()
    {
        File.WriteAllText(DataPath, "{}");
        using var locked = File.Open(DataPath, FileMode.Open, FileAccess.Read, FileShare.Read);
        _file.Save(new TaskData());
        _file.Save(new TaskData());

        Assert.Single(_warnings);
    }
}
