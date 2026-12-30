using Avalonia;
using Avalonia.Headless;
using Dashy.App.Hosting;
using Dashy.Core.Storage;

[assembly: AvaloniaTestApplication(typeof(Dashy.Desktop.Tests.HeadlessApp))]
[assembly: AvaloniaTestIsolation(AvaloniaTestIsolationLevel.PerAssembly)]

namespace Dashy.Desktop.Tests;

/// <summary>Runs the interface without a screen, with data in a folder of its own.</summary>
public sealed class HeadlessApp : IDisposable
{
    private readonly HeadlessUnitTestSession _session = HeadlessUnitTestSession.GetOrStartForAssembly(typeof(HeadlessApp).Assembly);

    public string Folder { get; } = Directory.CreateTempSubdirectory("dashy-tests-").FullName;

    internal List<string> Warnings { get; } = [];

    public static AppBuilder BuildAvaloniaApp() => AppBuilder.Configure<App>()
        .UseSkia()
        .WithInterFont()
        .UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false });

    public Task Run(Action test) => _session.Dispatch(test, TestContext.Current.CancellationToken);

    public Task Run(Func<Task> test) => _session.Dispatch(
        async () =>
        {
            await test();
            return true;
        },
        TestContext.Current.CancellationToken);

    internal DataFile<T> FileFor<T>(string name)
        where T : class, new() =>
        new(new JsonStore<T>(Path.Combine(Folder, name), TimeProvider.System, value => value), name, Log(), Warnings.Add);

    internal ErrorLog Log() => new(Path.Combine(Folder, "dashy.log"));

    /// <summary>The session belongs to the whole run and ends with it.</summary>
    public void Dispose() => Directory.Delete(Folder, recursive: true);
}
