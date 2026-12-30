using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Dashy.App.Prompter;
using Dashy.Core.Prompter;

namespace Dashy.Desktop.Captions;

/// <summary>What is being said, in large letters. It looks like the teleprompter and shares its settings.</summary>
internal sealed partial class CaptionStage : UserControl
{
    public CaptionStage()
    {
        InitializeComponent();
        EndButton.Click += (_, _) => Ended?.Invoke(this, EventArgs.Empty);
    }

    public event EventHandler? Ended;

    public static Size SizeFor(PrompterSettings settings) => new(StageLayout.WidthFor(settings), StageLayout.CaptionHeightFor(settings));

    public void Show(PrompterSession session)
    {
        var settings = session.Settings;
        CaptionLines.FontSize = settings.TextSize;
        CaptionLines.LineHeight = settings.TextSize * StageLayout.LineRatio;
        CaptionLines.TextAlignment = settings.IsCentered ? TextAlignment.Center : TextAlignment.Left;
        StatusText.Text = session.CaptionStatus;
        SaidText.Text = session.Said;
        SayingText.Text = session.Said.Length > 0 && session.Saying.Length > 0 ? $" {session.Saying}" : session.Saying;
    }
}
