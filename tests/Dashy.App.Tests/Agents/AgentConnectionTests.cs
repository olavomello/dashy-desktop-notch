using System.IO;
using Dashy.App.Agents;
using Dashy.App.Hosting;
using Dashy.Core.Agents;

namespace Dashy.App.Tests.Agents;

public sealed class AgentConnectionTests : IDisposable
{
    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("dashy-agents-");
    private readonly string _path;
    private readonly AgentConnection _connection;

    public AgentConnectionTests()
    {
        _path = Path.Combine(_folder.FullName, "settings.json");
        _connection = new AgentConnection(AgentKind.Claude, _path, @"C:\Dashy\Dashy.Hook.exe", new ErrorLog(Path.Combine(_folder.FullName, "log")));
    }

    public void Dispose() => _folder.Delete(recursive: true);

    [Fact]
    public void Copilot_gets_a_file_that_goes_away_again()
    {
        var home = _folder.CreateSubdirectory("copilot").FullName;
        var path = Path.Combine(home, "hooks", "dashy.json");
        var copilot = new AgentConnection(AgentKind.Copilot, path, @"C:\Dashy\Dashy.Hook.exe", new ErrorLog(Path.Combine(_folder.FullName, "log")));
        Assert.True(copilot.IsFound);

        Assert.Null(copilot.Connect());
        Assert.Null(copilot.Connect());
        Assert.True(copilot.IsConnected);

        Assert.Null(copilot.Disconnect());
        Assert.False(copilot.HasEntries);
        Assert.Empty(Directory.GetFiles(Path.Combine(home, "hooks")));
    }

    [Fact]
    public void Tells_when_it_changed()
    {
        var changes = new List<bool>();
        _connection.Changed += (_, _) => changes.Add(_connection.IsConnected);
        Assert.Null(_connection.Connect());
        Assert.Null(_connection.Disconnect());
        Assert.Equal([true, false], changes);

        File.WriteAllText(_path, "not json");
        Assert.NotNull(_connection.Connect());
        Assert.Equal(2, changes.Count);
    }

    [Fact]
    public void Gemini_needs_Antigravity()
    {
        var home = _folder.CreateSubdirectory(".gemini");
        var gemini = new AgentConnection(AgentKind.Gemini, Path.Combine(home.FullName, "config", "hooks.json"), @"C:\Dashy\Dashy.Hook.exe", new ErrorLog(Path.Combine(_folder.FullName, "log")));
        Assert.False(gemini.IsFound);

        home.CreateSubdirectory("antigravity-cli");
        Assert.True(gemini.IsFound);
        Assert.Null(gemini.Connect());
        Assert.True(gemini.IsConnected);
        Assert.Null(gemini.Disconnect());
        Assert.False(gemini.HasEntries);
    }

    [Fact]
    public void Keeps_a_copy_of_the_file_from_before()
    {
        File.WriteAllText(_path, """{"theme":"dark"}""");

        Assert.Null(_connection.Connect());
        Assert.Null(_connection.Connect());

        Assert.True(_connection.IsConnected);
        Assert.Contains("dark", File.ReadAllText(_path), StringComparison.Ordinal);
        Assert.Equal("""{"theme":"dark"}""", File.ReadAllText(_path + ".before-dashy"));

        Assert.Null(_connection.Disconnect());
        Assert.False(_connection.HasEntries);
        Assert.Equal(2, _folder.GetFiles().Length);
    }

    [Fact]
    public void Starts_the_file_when_there_is_none()
    {
        Assert.False(_connection.IsConnected);
        Assert.Null(_connection.Connect());
        Assert.True(_connection.IsConnected);
    }

    [Fact]
    public void Leaves_a_file_it_does_not_understand_alone()
    {
        File.WriteAllText(_path, "{ // mine\n}");

        Assert.Contains(_path, _connection.Connect(), StringComparison.Ordinal);

        Assert.Equal("{ // mine\n}", File.ReadAllText(_path));
        Assert.DoesNotContain(_folder.GetFiles(), f => f.Extension == ".tmp");
    }

    [Fact]
    public void Says_when_the_file_cannot_be_written()
    {
        File.WriteAllText(_path, "{}");
        using (File.Open(_path, FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            Assert.NotNull(_connection.Connect());
        }

        Assert.Equal("{}", File.ReadAllText(_path));
        Assert.DoesNotContain(_folder.GetFiles(), f => f.Extension == ".tmp");
    }

    [Fact]
    public void Knows_when_the_agent_is_not_there() =>
        Assert.False(new AgentConnection(AgentKind.Codex, Path.Combine(_folder.FullName, "none", "hooks.json"), "", new ErrorLog("")).IsFound);
}
