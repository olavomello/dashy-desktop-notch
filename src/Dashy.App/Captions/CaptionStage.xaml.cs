using System.Windows;
using System.Windows.Controls;
using Dashy.App.Prompter;
using Dashy.Core.Prompter;

namespace Dashy.App.Captions;

/// <summary>What is being said, in large letters. It looks like the teleprompter and shares its settings.</summary>
internal sealed partial class CaptionStage : UserControl
{
    private const double Frame = 58;

    public CaptionStage()
    {
        InitializeComponent();
        EndButton.Click += (_, _) => Ended?.Invoke(this, EventArgs.Empty);
    }

    public event EventHandler? Ended;

    public static Size SizeFor(PrompterSettings settings) =>
        new(PrompterStage.WidthFor(settings), Math.Ceiling(settings.Lines * settings.TextSize * PrompterStage.LineRatio) + Frame);

    public void Apply(PrompterSettings settings)
    {
        CaptionLines.FontSize = settings.TextSize;
        CaptionLines.LineHeight = settings.TextSize * PrompterStage.LineRatio;
        CaptionLines.TextAlignment = settings.IsCentered ? TextAlignment.Center : TextAlignment.Left;
    }

    public void Show(string status, string said, string saying)
    {
        StatusText.Text = status;
        SaidText.Text = said;
        SayingText.Text = said.Length > 0 && saying.Length > 0 ? $" {saying}" : saying;
    }
}
