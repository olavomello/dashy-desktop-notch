using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;

namespace Dashy.App.Shell;

/// <summary>
/// Reports copied text, from the moment it is created until it is disposed. The clipboard is private, so create it
/// only while the user expects it.
/// </summary>
internal sealed class ClipboardWatcher : IDisposable
{
    private const int ClipboardChanged = 0x031D;
    private const int Attempts = 5;

    private readonly DispatcherTimer _read = new() { Interval = TimeSpan.FromMilliseconds(100) };
    private readonly HwndSource _window;
    private readonly Action<string> _onCopied;
    private int _attemptsLeft;

    public ClipboardWatcher(Window window, Action<string> onCopied)
    {
        _onCopied = onCopied;
        _window = HwndSource.FromHwnd(new WindowInteropHelper(window).EnsureHandle())
            ?? throw new InvalidOperationException("The window is closed.");
        if (!AddClipboardFormatListener(_window.Handle))
        {
            throw new Win32Exception();
        }

        _window.AddHook(OnMessage);
        _read.Tick += (_, _) => Read();
    }

    public void Dispose()
    {
        _read.Stop();
        _window.RemoveHook(OnMessage);
        _ = RemoveClipboardFormatListener(_window.Handle);
    }

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool AddClipboardFormatListener(IntPtr window);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool RemoveClipboardFormatListener(IntPtr window);

    private IntPtr OnMessage(IntPtr window, int message, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (message == ClipboardChanged)
        {
            _attemptsLeft = Attempts;
            _read.Start();
        }

        return IntPtr.Zero;
    }

    private void Read()
    {
        try
        {
            var text = Clipboard.ContainsText() ? Clipboard.GetText() : "";
            _read.Stop();
            if (text.Length > 0)
            {
                _onCopied(text);
            }
        }
        catch (ExternalException) when (--_attemptsLeft > 0)
        {
            // Another app is using the clipboard. The timer tries again.
        }
        catch (ExternalException)
        {
            // It stayed busy. The user can copy again or paste the address by hand.
            _read.Stop();
        }
    }
}
