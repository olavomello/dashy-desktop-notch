using System.Globalization;
using Avalonia.Controls;
using Dashy.App;
using Dashy.App.Prompter;
using Dashy.Core.Prompter;

namespace Dashy.Desktop.Prompter;

/// <summary>Where a script is written, pasted or taken from a file.</summary>
internal sealed partial class PrompterView : UserControl
{
    public PrompterView()
    {
        InitializeComponent();
        ScriptBox.MaxLength = Script.MaxLength;
        ScriptBox.PropertyChanged += (_, e) =>
        {
            if (e.Property == TextBox.TextProperty)
            {
                TextChanged?.Invoke(this, ScriptBox.Text ?? "");
            }
        };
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
        if ((ScriptBox.Text ?? "") != session.Text)
        {
            ScriptBox.Text = session.Text;
        }

        var script = session.Script;
        ClearButton.IsVisible = session.Text.Length > 0;
        StartButton.IsEnabled = script.Words.Count > 0;
        LengthText.Text = script.Words.Count == 0 ? "" : string.Format(
            CultureInfo.InvariantCulture, Strings.PrompterLength, script.Words.Count, StageLayout.Clock(script.TimeAt(session.Settings.Pace)));
        ListenButton.Content = session.ListenAction;
        Note.Text = session.Note;
    }
}
