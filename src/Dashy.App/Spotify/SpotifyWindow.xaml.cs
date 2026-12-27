using System.Windows;
using Microsoft.Web.WebView2.Core;

namespace Dashy.App.Spotify;

/// <summary>
/// Spotify's own web player, unchanged, in a window of the app. The user signs in on Spotify's page; nothing is read
/// from it or written to it. What is playing reaches the notch through Windows, as with any other player.
/// </summary>
internal sealed partial class SpotifyWindow : Window
{
    private readonly Action<Uri> _openOutside;

    public SpotifyWindow(Action<Uri> openOutside)
    {
        _openOutside = openOutside;
        InitializeComponent();
    }

    /// <summary>The sound started or stopped.</summary>
    public event EventHandler? SoundChanged;

    /// <summary>The page can no longer run.</summary>
    public event EventHandler? Failed;

    public bool IsPlaying => Web.CoreWebView2 is { IsDocumentPlayingAudio: true };

    /// <param name="folder">Where the sign-in and the page's own data are kept.</param>
    public async Task LoadAsync(string folder)
    {
        var options = new CoreWebView2EnvironmentOptions { Language = Strings.Culture.Name };
        await Web.EnsureCoreWebView2Async(await CoreWebView2Environment.CreateAsync(null, folder, options));
        var core = Web.CoreWebView2;
        Restrict(core.Settings);
        core.NavigationStarting += OnNavigationStarting;
        core.NewWindowRequested += OnNewWindowRequested;
        core.PermissionRequested += OnPermissionRequested;
        core.IsDocumentPlayingAudioChanged += (_, _) => SoundChanged?.Invoke(this, EventArgs.Empty);
        core.ProcessFailed += OnProcessFailed;
        core.Navigate(SpotifyPages.Home.AbsoluteUri);
    }

    protected override void OnClosed(EventArgs e)
    {
        base.OnClosed(e);
        Web.Dispose();
    }

    /// <summary>The page is a website, so it gets no way into the app.</summary>
    private static void Restrict(CoreWebView2Settings settings)
    {
        settings.AreHostObjectsAllowed = false;
        settings.IsWebMessageEnabled = false;
        settings.AreDevToolsEnabled = false;
        settings.IsStatusBarEnabled = false;
        settings.IsPasswordAutosaveEnabled = false;
        settings.IsGeneralAutofillEnabled = false;
    }

    private static void OnPermissionRequested(object? sender, CoreWebView2PermissionRequestedEventArgs e)
    {
        if (e.PermissionKind != CoreWebView2PermissionKind.Autoplay)
        {
            e.State = CoreWebView2PermissionState.Deny;
        }
    }

    private void OnNavigationStarting(object? sender, CoreWebView2NavigationStartingEventArgs e)
    {
        var page = new Uri(e.Uri);
        if (!SpotifyPages.IsAllowed(page))
        {
            e.Cancel = true;
            OpenOutside(page, e.IsUserInitiated);
        }
    }

    private void OnNewWindowRequested(object? sender, CoreWebView2NewWindowRequestedEventArgs e)
    {
        e.Handled = true;
        if (!Uri.TryCreate(e.Uri, UriKind.Absolute, out var page))
        {
            return;
        }

        if (SpotifyPages.IsAllowed(page))
        {
            Web.CoreWebView2.Navigate(page.AbsoluteUri);
        }
        else
        {
            OpenOutside(page, e.IsUserInitiated);
        }
    }

    private void OpenOutside(Uri page, bool isUserInitiated)
    {
        if (isUserInitiated && page.Scheme == Uri.UriSchemeHttps)
        {
            _openOutside(page);
        }
    }

    private void OnProcessFailed(object? sender, CoreWebView2ProcessFailedEventArgs e)
    {
        if (e.ProcessFailedKind is CoreWebView2ProcessFailedKind.BrowserProcessExited or CoreWebView2ProcessFailedKind.RenderProcessExited)
        {
            Failed?.Invoke(this, EventArgs.Empty);
        }
    }
}
