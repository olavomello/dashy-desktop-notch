using System.IO;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Threading;
using Dashy.App.Hosting;
using Dashy.App.Panel;
using Dashy.Core.Notch;
using Dashy.Core.Prompter;
using Microsoft.Win32;

namespace Dashy.App.Prompter;

/// <summary>A script to read aloud from the notch, right under the camera.</summary>
internal sealed class PrompterModule : INotchModule
{
    private readonly PrompterView _view = new();
    private readonly PrompterStage _stage = new();
    private readonly DispatcherTimer _saving = new() { Interval = TimeSpan.FromSeconds(1) };
    private readonly SettingsSession _session;
    private readonly DataFile<PrompterData> _file;
    private readonly TimeProvider _time;
    private readonly ErrorLog _log;
    private Script _script;
    private bool _isChoosing;
    private int _version;

    public PrompterModule(DataFile<PrompterData> file, SettingsSession session, TimeProvider time, ErrorLog log)
    {
        (_file, _session, _time, _log) = (file, session, time, log);
        _view.Text = file.Load().Text;
        _script = Script.Parse(_view.Text);
        _view.TextChanged += (_, text) => Take(text);
        _view.OpenRequested += (_, _) => Choose();
        _view.StartRequested += (_, _) => Start();
        _view.SettingsRequested += (_, _) => SettingsRequested?.Invoke(this, EventArgs.Empty);
        _stage.Ended += (_, _) => End();
        _stage.PaceRequested += (_, change) => _session.ChangePrompter(p => p with { Pace = p.Pace + change });
        _session.Changed += OnSettingsChanged;
        _saving.Tick += (_, _) => Save();
        Show();
    }

    public event EventHandler? Changed;

    public event EventHandler? Called;

    /// <summary>Reading needs no keyboard, so it goes back to the app the user was in.</summary>
    public event EventHandler? Finished;

    public event EventHandler? SettingsRequested;

    public ModuleKind Kind => ModuleKind.Prompter;

    public string Name => Strings.Prompter;

    public string Glyph => "\uE736";

    public FrameworkElement View => _view;

    public FrameworkElement? ActivityView => null;

    public bool IsAvailable => true;

    public bool HasActivity => false;

    public bool HasFailed => false;

    public NotchStage? Stage { get; private set; }

    private PrompterSettings Settings => _session.Current.Prompter;

    public void PressShortcut() => _stage.Toggle();

    /// <summary>Takes the text of a file, off this thread since it may be large or far away.</summary>
    public async Task OpenAsync(string path)
    {
        var version = ++_version;
        try
        {
            _view.ShowNote(Strings.PrompterOpening);
            var text = await Task.Run(() => ScriptFile.Read(path, ReadRichText));
            if (version != _version)
            {
                return;
            }

            _view.Text = text;
            _view.ShowNote(text.Length == 0 ? Strings.PrompterNoText : null);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or InvalidDataException or NotSupportedException)
        {
            _log.Write("open script", e);
            if (version == _version)
            {
                _view.ShowNote(ScriptFile.CanRead(path) ? Strings.PrompterUnreadable : Strings.PrompterWrongKind);
            }
        }
    }

    public void Dispose()
    {
        if (_saving.IsEnabled)
        {
            Save();
        }

        _version++;
        _stage.Stop();
        _session.Changed -= OnSettingsChanged;
    }

    internal void Start()
    {
        if (_script.Words.Count == 0)
        {
            return;
        }

        Finished?.Invoke(this, EventArgs.Empty);
        _stage.Start(new ScriptReading(_script, Settings.Pace, TimeSpan.FromSeconds(Settings.Countdown), _time), Settings);
        ShowStage();
    }

    internal void End()
    {
        _stage.Stop();
        Stage = null;
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>The control that reads it belongs to one thread, so it gets one of its own.</summary>
    private static string ReadRichText(string rich)
    {
        var text = "";
        Exception? problem = null;
        var thread = new Thread(() =>
        {
            try
            {
                var document = new FlowDocument();
                var all = new TextRange(document.ContentStart, document.ContentEnd);
                using var stream = new MemoryStream(System.Text.Encoding.Latin1.GetBytes(rich));
                all.Load(stream, DataFormats.Rtf);
                text = all.Text;
            }
            catch (Exception e) when (e is ArgumentException or InvalidOperationException or System.Windows.Markup.XamlParseException)
            {
                problem = e;
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        return problem is null ? text : throw new InvalidDataException("Damaged rich text.", problem);
    }

    private void Take(string text)
    {
        _script = Script.Parse(text);
        _view.ShowNote(null);
        _saving.Stop();
        _saving.Start();
        Show();
    }

    private void Save()
    {
        _saving.Stop();
        _file.Save(new PrompterData { Text = _view.Text });
    }

    private async void Choose()
    {
        if (_isChoosing)
        {
            return;
        }

        _isChoosing = true;
        var dialog = new OpenFileDialog
        {
            Title = Strings.PrompterOpenTitle,
            Filter = $"{Strings.PrompterFiles}|{string.Join(';', ScriptFile.Extensions.Select(e => $"*{e}"))}",
        };
        var isChosen = dialog.ShowDialog() == true;
        _isChoosing = false;
        if (isChosen)
        {
            await OpenAsync(dialog.FileName);
        }

        // The dialog took the pointer away, which closed the notch.
        Called?.Invoke(this, EventArgs.Empty);
    }

    private void OnSettingsChanged(object? sender, EventArgs e)
    {
        Show();
        if (Stage is not null)
        {
            _stage.Apply(Settings);
            ShowStage();
        }
    }

    private void Show() => _view.Show(_script, Settings.Pace);

    private void ShowStage()
    {
        var stage = new NotchStage(_stage, PrompterStage.SizeFor(Settings), Settings.IsPrivate);
        if (stage != Stage)
        {
            Stage = stage;
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }
}
