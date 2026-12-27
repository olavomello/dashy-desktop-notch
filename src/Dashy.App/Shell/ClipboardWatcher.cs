using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows.Interop;
using System.Windows.Threading;

namespace Dashy.App.Shell;

/// <summary>
/// Reports that something was copied, from the moment it is created until it is disposed. The clipboard is private,
/// so create it only while the user expects it.
/// </summary>
internal sealed class ClipboardWatcher : IDisposable
{
    private const int ClipboardChanged = 0x031D;
    private const int Attempts = 5;
    private const int MessageOnly = -3;

    private readonly DispatcherTimer _read = new() { Interval = TimeSpan.FromMilliseconds(100) };
    private readonly HwndSource _window = new(new HwndSourceParameters("Dashy clipboard") { ParentWindow = MessageOnly, WindowStyle = 0 });
    private readonly Action _onCopied;
    private int _attemptsLeft;

    /// <param name="onCopied">Reads the clipboard. An <see cref="ExternalException"/> means it is busy, so it is called again.</param>
    public ClipboardWatcher(Action onCopied)
    {
        _onCopied = onCopied;
        if (!AddClipboardFormatListener(_window.Handle))
        {
            var error = new Win32Exception();
            _window.Dispose();
            throw error;
        }

        _window.AddHook(OnMessage);
        _read.Tick += (_, _) => Read();
    }

    public void Dispose()
    {
        _read.Stop();
        _window.RemoveHook(OnMessage);
        _ = RemoveClipboardFormatListener(_window.Handle);
        _window.Dispose();
    }

    /// <summary>Changes with every copy, in any app.</summary>
    [DllImport("user32.dll", EntryPoint = "GetClipboardSequenceNumber")]
    public static extern uint CurrentVersion();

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
            _onCopied();
            _read.Stop();
        }
        catch (ExternalException) when (--_attemptsLeft > 0)
        {
            // Another app is using the clipboard. The timer tries again.
        }
        catch (ExternalException)
        {
            // It stayed busy. The user can copy again.
            _read.Stop();
        }
    }
}
