using System.ComponentModel;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Threading;
using Dashy.App.Hosting;
using Microsoft.Web.WebView2.Core;

namespace Dashy.App.Spotify;

/// <summary>Keeps the Spotify window: closing it only hides it, so the music goes on.</summary>
/// <param name="folder">Where the sign-in and the page's own data are kept.</param>
/// <param name="openOutside">Opens a page in the browser.</param>
internal sealed class SpotifyPlayer(string folder, Action<Uri> openOutside, ErrorLog log) : IDisposable
{
    private readonly DispatcherTimer _check = new() { Interval = TimeSpan.FromSeconds(15) };
    private SpotifyWindow? _window;
    private IdleRule _idle = new();

    /// <summary>Raised when <see cref="IsOpen"/> changes.</summary>
    public event EventHandler? Changed;

    /// <summary>True while Spotify is running, on the screen or not.</summary>
    public bool IsOpen => _window is not null;

    /// <summary>Shows Spotify. False when it cannot run on this computer.</summary>
    public async Task<bool> OpenAsync()
    {
        if (_window is { } open)
        {
            BringUp(open);
            return true;
        }

        var window = Create();
        BringUp(window);
        try
        {
            await window.LoadAsync(folder);
            return true;
        }
        catch (Exception e) when (e is WebView2RuntimeNotFoundException or COMException or IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            // Closed by the user while it was still loading is not a failure.
            if (_window != window)
            {
                return true;
            }

            log.Write("open spotify", e);
            Release();
            return false;
        }
    }

    public void Dispose()
    {
        _check.Tick -= OnCheck;
        Release();
    }

    private static void BringUp(SpotifyWindow window)
    {
        window.Show();
        if (window.WindowState == WindowState.Minimized)
        {
            window.WindowState = WindowState.Normal;
        }

        window.Activate();
    }

    private SpotifyWindow Create()
    {
        var window = new SpotifyWindow(openOutside);
        window.Closing += OnClosing;
        window.Failed += OnFailed;
        window.SoundChanged += OnSoundChanged;
        _window = window;
        _idle = new IdleRule();
        _check.Tick -= OnCheck;
        _check.Tick += OnCheck;
        _check.Start();
        Changed?.Invoke(this, EventArgs.Empty);
        return window;
    }

    private void OnClosing(object? sender, CancelEventArgs e)
    {
        e.Cancel = true;
        Check(); // Still on the screen, so the wait starts now.
        _window?.Hide();
    }

    private void OnFailed(object? sender, EventArgs e) => _check.Dispatcher.BeginInvoke(Release);

    /// <summary>Checked as it happens, so that a short play is not missed between two checks.</summary>
    private void OnSoundChanged(object? sender, EventArgs e) => _check.Dispatcher.BeginInvoke(Check);

    private void OnCheck(object? sender, EventArgs e) => Check();

    private void Check()
    {
        if (_window is { } window && _idle.IsOver(window.IsVisible, window.IsPlaying, DateTimeOffset.UtcNow))
        {
            Release();
        }
    }

    private void Release()
    {
        _check.Stop();
        if (_window is not { } window)
        {
            return;
        }

        _window = null;
        window.Closing -= OnClosing;
        window.Failed -= OnFailed;
        window.SoundChanged -= OnSoundChanged;
        window.Close();
        Changed?.Invoke(this, EventArgs.Empty);
    }
}
