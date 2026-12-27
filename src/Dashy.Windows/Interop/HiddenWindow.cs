using System.ComponentModel;
using System.Runtime.InteropServices;

namespace Dashy.Windows.Interop;

/// <summary>
/// An invisible window that receives system messages. Create, use and dispose it on one thread that pumps messages.
/// </summary>
internal sealed class HiddenWindow : IDisposable
{
    private const uint PopupStyle = 0x80000000;
    private const uint ToolWindowStyle = 0x80;
    private const uint NoActivateStyle = 0x08000000;
    private const nint MessageOnlyParent = -3;

    private readonly Action<uint, nint, nint> _onMessage;
    private readonly WindowProcedure _procedure; // Windows keeps only the raw pointer, so this field keeps it alive.
    private readonly string _className = "Dashy." + Guid.NewGuid().ToString("N");
    private readonly nint _instance = NativeMethods.GetModuleHandleW(null);
    private readonly uint _threadId = NativeMethods.GetCurrentThreadId();

    /// <param name="receivesBroadcasts">
    /// Display changes are only sent to top-level windows, so message-only windows never see them.
    /// </param>
    public HiddenWindow(Action<uint, nint, nint> onMessage, bool receivesBroadcasts = false)
    {
        _onMessage = onMessage;
        _procedure = OnNativeMessage;
        var windowClass = new WindowClass
        {
            Size = (uint)Marshal.SizeOf<WindowClass>(),
            Procedure = Marshal.GetFunctionPointerForDelegate(_procedure),
            Instance = _instance,
            ClassName = _className,
        };
        if (NativeMethods.RegisterClassExW(windowClass) == 0)
        {
            throw new Win32Exception();
        }

        using var pixels = new PhysicalPixelScope();
        Handle = NativeMethods.CreateWindowExW(
            ToolWindowStyle | NoActivateStyle, _className, null, PopupStyle, 0, 0, 0, 0,
            receivesBroadcasts ? 0 : MessageOnlyParent, 0, _instance, 0);
        if (Handle == 0)
        {
            var error = Marshal.GetLastPInvokeError();
            _ = NativeMethods.UnregisterClassW(_className, _instance);
            throw new Win32Exception(error);
        }
    }

    public nint Handle { get; private set; }

    public bool IsOwnedByCurrentThread => NativeMethods.GetCurrentThreadId() == _threadId;

    public void Dispose()
    {
        if (Handle == 0)
        {
            return;
        }

        _ = NativeMethods.DestroyWindow(Handle);
        _ = NativeMethods.UnregisterClassW(_className, _instance);
        Handle = 0;
    }

    private nint OnNativeMessage(nint window, uint message, nint wParam, nint lParam)
    {
        _onMessage(message, wParam, lParam);
        return NativeMethods.DefWindowProcW(window, message, wParam, lParam);
    }
}
