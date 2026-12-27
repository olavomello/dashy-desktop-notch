using System.Windows;

namespace Dashy.App;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // There is no window yet, so exit instead of staying alive unseen.
        Shutdown();
    }
}
