using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using Dashy.Core.Prompter;

namespace Dashy.App.Prompter;

/// <summary>Where a script is written, pasted or taken from a file.</summary>
internal sealed partial class PrompterView : UserControl
{
    public PrompterView()
    {
        InitializeComponent();
        ScriptBox.MaxLength = Script.MaxLength;
        ScriptBox.TextChanged += (_, _) => TextChanged?.Invoke(this, ScriptBox.Text);
        ClearButton.Click += (_, _) => ScriptBox.Clear();
        OpenButton.Click += (_, _) => OpenRequested?.Invoke(this, EventArgs.Empty);
        SettingsButton.Click += (_, _) => SettingsRequested?.Invoke(this, EventArgs.Empty);
        ListenButton.Click += (_, _) => ListenRequested?.Invoke(this, EventArgs.Empty);
        StartButton.Click += (_, _) => StartRequested?.Invoke(this, EventArgs.Empty);
    }

    public event EventHandler<string>? TextChanged;

    public event EventHandler? OpenRequested;

    public event EventHandler? SettingsRequested;

    public event EventHandler? StartRequested;

    public event EventHandler? ListenRequested;

    public string Text
    {
        get => ScriptBox.Text;
        set => ScriptBox.Text = value;
    }

    public void Show(Script script, int pace)
    {
        var isEmpty = script.Words.Count == 0;
        Hint.Visibility = ScriptBox.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
        ClearButton.Visibility = ScriptBox.Text.Length == 0 ? Visibility.Collapsed : Visibility.Visible;
        StartButton.IsEnabled = !isEmpty;
        LengthText.Text = isEmpty ? "" : string.Format(
            CultureInfo.InvariantCulture, Strings.PrompterLength, script.Words.Count, PrompterStage.Clock(script.TimeAt(pace)));
    }

    /// <param name="action">What the button for captions does now.</param>
    public void ShowListening(string action, string hint) => (ListenButton.Content, ListenButton.ToolTip) = (action, hint);

    public void ShowNote(string? note) => Note.Text = note;
}
