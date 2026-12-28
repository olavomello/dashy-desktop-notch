using System.Xml.Linq;

namespace Dashy.Windows.Tests;

public sealed class StorePackageTests
{
    [Fact]
    public void A_copy_from_elsewhere_works_as_always()
    {
        Assert.False(StorePackage.IsPresent);
        Assert.IsType<StartupService>(StorePackage.CreateStartup());
        Assert.Equal(Path.Combine(AppContext.BaseDirectory, "a.exe"), StorePackage.PathOf("a.exe"));
    }

    [Fact]
    public void Agents_find_the_program_at_a_place_that_does_not_change_with_the_version() =>
        Assert.EndsWith(@"\Microsoft\WindowsApps\a.exe", StorePackage.PathOf("a.exe", isPackage: true), StringComparison.Ordinal);

    [Fact]
    public void The_package_declares_what_the_app_uses()
    {
        var folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (!File.Exists(Path.Combine(folder.FullName, "VERSION")))
        {
            folder = folder.Parent!;
        }

        var manifest = XDocument.Load(Path.Combine(folder.FullName, "scripts", "installers", "store", "AppxManifest.xml"));
        string[] Values(string element, string name) => [.. manifest.Descendants().Where(e => e.Name.LocalName == element).Select(e => (string)e.Attribute(name)!)];

        Assert.Equal([StoreStartupService.TaskId], Values("StartupTask", "TaskId"));
        Assert.Equal(["Dashy.Hook.exe"], Values("ExecutionAlias", "Alias"));
        Assert.Contains("globalMediaControl", Values("Capability", "Name"));
    }
}
