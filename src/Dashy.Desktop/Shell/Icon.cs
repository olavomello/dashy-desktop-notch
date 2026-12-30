using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Media;

namespace Dashy.Desktop.Shell;

internal enum IconKind
{
    Timer,
    Calendar,
    Folder,
    File,
    Drop,
    Less,
    More,
    Play,
    Pause,
    Stop,
    Close,
    Open,
    Done,
    Script,
    Settings,
    Restart,
}

/// <summary>A line drawing in the color of the text. These systems do not have the icon font of Windows.</summary>
internal sealed class Icon : Control
{
    public static readonly StyledProperty<IconKind> KindProperty = AvaloniaProperty.Register<Icon, IconKind>(nameof(Kind));

    /// <summary>Every drawing is made for a square of this size.</summary>
    private const double Grid = 16;

    private static readonly Dictionary<IconKind, Geometry> Drawings = new Dictionary<IconKind, string>
    {
        [IconKind.Timer] = "M6,1.5 H10 M8,1.5 V3.5 M8,6 V9 L10,10.5 M13.5,9 A5.5,5.5 0 1 1 2.5,9 A5.5,5.5 0 1 1 13.5,9 Z",
        [IconKind.Calendar] = "M2,4.5 A1.5,1.5 0 0 1 3.5,3 H12.5 A1.5,1.5 0 0 1 14,4.5 V12.5 A1.5,1.5 0 0 1 12.5,14 H3.5 A1.5,1.5 0 0 1 2,12.5 Z M2,6.5 H14 M5,1.5 V4 M11,1.5 V4",
        [IconKind.Folder] = "M1.5,4 A1.5,1.5 0 0 1 3,2.5 H6 L8,4.5 H13 A1.5,1.5 0 0 1 14.5,6 V12 A1.5,1.5 0 0 1 13,13.5 H3 A1.5,1.5 0 0 1 1.5,12 Z",
        [IconKind.File] = "M3.5,1.5 H9 L12.5,5 V14.5 H3.5 Z M9,1.5 V5 H12.5",
        [IconKind.Drop] = "M8,2 V10 M4.5,6.5 L8,10 L11.5,6.5 M2,11 V14 H14 V11",
        [IconKind.Less] = "M3,8 H13",
        [IconKind.More] = "M3,8 H13 M8,3 V13",
        [IconKind.Play] = "M4.5,2.5 L13,8 L4.5,13.5 Z",
        [IconKind.Pause] = "M5,3 V13 M11,3 V13",
        [IconKind.Stop] = "M3.5,3.5 H12.5 V12.5 H3.5 Z",
        [IconKind.Close] = "M4,4 L12,12 M12,4 L4,12",
        [IconKind.Open] = "M4,2.5 H12 A1.5,1.5 0 0 1 13.5,4 V12 A1.5,1.5 0 0 1 12,13.5 H4 A1.5,1.5 0 0 1 2.5,12 V4 A1.5,1.5 0 0 1 4,2.5 Z",
        [IconKind.Done] = "M4,2.5 H12 A1.5,1.5 0 0 1 13.5,4 V12 A1.5,1.5 0 0 1 12,13.5 H4 A1.5,1.5 0 0 1 2.5,12 V4 A1.5,1.5 0 0 1 4,2.5 Z M5,8 L7.2,10.2 L11,6",
        [IconKind.Script] = "M2.5,3 H13.5 M2.5,6.5 H13.5 M2.5,10 H9 M2.5,13.5 H7 M11,9.5 L14.5,11.75 L11,14 Z",
        [IconKind.Settings] = "M2,4.5 H7 M11,4.5 H14 M2,11.5 H5 M9,11.5 H14 M11,4.5 A2,2 0 1 1 7,4.5 A2,2 0 1 1 11,4.5 Z M9,11.5 A2,2 0 1 1 5,11.5 A2,2 0 1 1 9,11.5 Z",
        [IconKind.Restart] = "M3,2.5 V6 H6.5 M3.2,6 A5.5,5.5 0 1 1 2.7,9.5",
    }.ToDictionary(d => d.Key, d => (Geometry)StreamGeometry.Parse(d.Value));

    static Icon()
    {
        AffectsRender<Icon>(KindProperty, TextElement.ForegroundProperty);
        WidthProperty.OverrideDefaultValue<Icon>(Grid);
        HeightProperty.OverrideDefaultValue<Icon>(Grid);
        IsHitTestVisibleProperty.OverrideDefaultValue<Icon>(false);
    }

    public IconKind Kind
    {
        get => GetValue(KindProperty);
        set => SetValue(KindProperty, value);
    }

    public override void Render(DrawingContext context)
    {
        var pen = new Pen(TextElement.GetForeground(this), 1.4, lineCap: PenLineCap.Round, lineJoin: PenLineJoin.Round);
        using (context.PushTransform(Matrix.CreateScale(Bounds.Width / Grid, Bounds.Height / Grid)))
        {
            context.DrawGeometry(null, pen, Drawings[Kind]);
        }
    }
}
