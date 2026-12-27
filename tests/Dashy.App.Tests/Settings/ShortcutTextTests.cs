using System.Windows.Input;
using Dashy.App.Settings;
using Dashy.Core.Platform;
using Dashy.Core.Settings;

namespace Dashy.App.Tests.Settings;

public class ShortcutTextTests
{
    [Fact]
    public void Describes_the_default() => Assert.Equal("Ctrl+Alt+D", ShortcutText.Format(AppSettings.DefaultShortcut));

    [Theory]
    [InlineData(Key.D1, ModifierKeys.Control | ModifierKeys.Shift, "Ctrl+Shift+1")]
    [InlineData(Key.F5, ModifierKeys.Windows, "Win+F5")]
    [InlineData(Key.Space, ModifierKeys.Alt, "Alt+Space")]
    public void Reads_what_was_pressed(Key key, ModifierKeys modifiers, string expected) =>
        Assert.Equal(expected, ShortcutText.Format(ShortcutText.FromKeys(key, modifiers)!));

    [Fact]
    public void Waits_for_a_key_that_is_not_a_modifier() =>
        Assert.Null(ShortcutText.FromKeys(Key.LeftCtrl, ModifierKeys.Control));
}
