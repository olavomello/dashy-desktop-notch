using Dashy.Core.Platform;
using Dashy.Windows.Interop;

namespace Dashy.Windows.Tests;

public class GlobalShortcutServiceTests
{
    private const ShortcutModifiers Unusual =
        ShortcutModifiers.Control | ShortcutModifiers.Alt | ShortcutModifiers.Shift | ShortcutModifiers.Windows;

    // F20 to F22, which common keyboards do not have.
    private static readonly Shortcut First = new(Unusual, 0x83);
    private static readonly Shortcut Second = new(Unusual, 0x84);
    private static readonly Shortcut Third = new(Unusual, 0x85);

    [Fact]
    public void A_taken_shortcut_is_refused_and_the_old_one_keeps_working()
    {
        using var other = new GlobalShortcutService();
        using var service = new GlobalShortcutService();
        Assert.True(other.TryRegister(First));
        Assert.True(service.TryRegister(Second));

        Assert.False(service.TryRegister(First));

        Assert.False(other.TryRegister(Second)); // Still held by the service.
        Assert.True(IsPressedDelivered(service));
    }

    [Fact]
    public void A_new_shortcut_releases_the_old_one()
    {
        using var other = new GlobalShortcutService();
        using var service = new GlobalShortcutService();
        Assert.True(service.TryRegister(Third));
        Assert.True(service.TryRegister(Third));
        Assert.True(service.TryRegister(Second));

        Assert.True(other.TryRegister(Third));
        Assert.True(IsPressedDelivered(service));
    }

    [Fact]
    public void Unregister_and_dispose_release_the_shortcut()
    {
        using var other = new GlobalShortcutService();
        var service = new GlobalShortcutService();
        Assert.True(service.TryRegister(First));
        service.Unregister();
        Assert.False(IsPressedDelivered(service));
        Assert.True(other.TryRegister(First));

        Assert.True(service.TryRegister(Second));
        service.Dispose();
        service.Dispose();
        Assert.True(other.TryRegister(Second));
        Assert.Throws<ObjectDisposedException>(() => service.TryRegister(First));
    }

    [Theory]
    [InlineData(0, ShortcutModifiers.Control)]
    [InlineData(-1, ShortcutModifiers.Control)]
    [InlineData(0x100, ShortcutModifiers.Control)]
    [InlineData(0x83, (ShortcutModifiers)0x100)]
    public void An_invalid_shortcut_is_refused(int virtualKey, ShortcutModifiers modifiers)
    {
        using var service = new GlobalShortcutService();
        Assert.False(service.TryRegister(new Shortcut(modifiers, virtualKey)));
    }

    [Fact]
    public void Another_thread_cannot_change_the_shortcut()
    {
        using var service = new GlobalShortcutService();
        Exception? error = null;
        var thread = new Thread(() => error = Record.Exception(() => service.TryRegister(First)));
        thread.Start();
        thread.Join();
        Assert.IsType<InvalidOperationException>(error);
    }

    private static bool IsPressedDelivered(GlobalShortcutService service)
    {
        var pressed = false;
        void OnPressed(object? sender, EventArgs e) => pressed = true;
        service.Pressed += OnPressed;
        Assert.True(NativeMethods.PostMessageW(
            service.WindowHandle, GlobalShortcutService.HotKeyMessage, service.CurrentId, 0));
        MessagePump.RunUntil(() => pressed, 200);
        service.Pressed -= OnPressed;
        return pressed;
    }
}
