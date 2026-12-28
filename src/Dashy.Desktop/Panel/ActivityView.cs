using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Dashy.Desktop.Shell;

namespace Dashy.Desktop.Panel;

/// <summary>The one line of the closed notch while something goes on.</summary>
internal sealed class ActivityView : DockPanel
{
    private readonly TextBlock _title = new() { FontSize = 13, FontWeight = FontWeight.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center };
    private readonly TextBlock _detail = new() { FontSize = 13, Margin = new Thickness(10, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };

    public ActivityView(IconKind icon, bool hidesClock)
    {
        HidesClock = hidesClock;
        var drawing = new Icon { Kind = icon, Margin = new Thickness(0, 0, 8, 0), Classes = { "accent" } };
        _detail.Classes.Add("muted");
        SetDock(drawing, Dock.Left);
        SetDock(_detail, Dock.Right);
        Children.AddRange([drawing, _detail, _title]);
    }

    /// <summary>True when it needs the place of the clock.</summary>
    public bool HidesClock { get; }

    public void Show(string title, string? detail = null) => (_title.Text, _detail.Text) = (title, detail);
}
