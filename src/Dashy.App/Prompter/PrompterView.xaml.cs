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

    public void Show(PrompterSession session)
    {
        if (ScriptBox.Text != session.Text)
        {
            ScriptBox.Text = session.Text;
        }

        var script = session.Script;
        var isEmpty = script.Words.Count == 0;
        Hint.Visibility = ScriptBox.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
        ClearButton.Visibility = ScriptBox.Text.Length == 0 ? Visibility.Collapsed : Visibility.Visible;
        StartButton.IsEnabled = !isEmpty;
        LengthText.Text = isEmpty ? "" : string.Format(
            CultureInfo.InvariantCulture, Strings.PrompterLength, script.Words.Count, StageLayout.Clock(script.TimeAt(session.Settings.Pace)));
        (ListenButton.Content, ListenButton.ToolTip) = (session.ListenAction, Strings.ListenHint);
        Note.Text = session.Note;
    }
}
