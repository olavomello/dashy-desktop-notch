using System.IO;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Threading;
using Dashy.App.Captions;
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
    private readonly ListenSession _listening;
    private readonly CaptionStage _captions = new();
    private readonly TimeProvider _time;
    private readonly ErrorLog _log;
    private Script _script;
    private bool _isChoosing;
    private bool _showsListening;
    private int _version;

    public PrompterModule(DataFile<PrompterData> file, SettingsSession session, ListenSession listening, TimeProvider time, ErrorLog log)
    {
        (_file, _session, _listening, _time, _log) = (file, session, listening, time, log);
        _view.Text = file.Load().Text;
        _script = Script.Parse(_view.Text);
        _view.TextChanged += (_, text) => Take(text);
        _view.OpenRequested += (_, _) => Choose();
        _view.StartRequested += (_, _) => Start();
        _view.SettingsRequested += (_, _) => SettingsRequested?.Invoke(this, EventArgs.Empty);
        _stage.Ended += (_, _) => End();
        _stage.PaceRequested += (_, change) => _session.ChangePrompter(p => p with { Pace = p.Pace + change });
        _session.Changed += OnSettingsChanged;
        _view.ListenRequested += (_, _) => _ = _listening.PressAsync(_session.Current.Captions);
        _captions.Ended += (_, _) => _listening.Stop();
        _listening.CanStart = () => Stage is null;
        _listening.Changed += (_, _) => ShowListening();
        _saving.Tick += (_, _) => Save();
        Show();
        ShowListening();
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

    private bool IsListening => _listening.Step is ListenStep.Starting or ListenStep.Listening;

    /// <summary>Pauses or goes on with a script, and ends captions.</summary>
    public void PressShortcut()
    {
        if (IsListening)
        {
            _listening.Stop();
        }
        else
        {
            _stage.Toggle();
        }
    }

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
        ShowStage(_stage, PrompterStage.SizeFor(Settings));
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
        ShowListening();
        if (Stage is not null && !IsListening)
        {
            _stage.Apply(Settings);
            ShowStage(_stage, PrompterStage.SizeFor(Settings));
        }
    }

    private void Show() => _view.Show(_script, Settings.Pace);

    private void ShowListening()
    {
        var missing = ListenText.Megabytes(_listening.MissingFor(_session.Current.Captions));
        _view.ShowListening(ListenText.ActionOf(_listening.Step), Strings.ListenHint);
        if (ListenText.NoteOf(_listening.Step, missing, _listening.Progress) is { } note)
        {
            _showsListening = true;
            _view.ShowNote(note);
        }
        else if (_showsListening)
        {
            _showsListening = false;
            _view.ShowNote(null);
        }

        if (IsListening)
        {
            if (Stage?.View != _captions)
            {
                _stage.Stop();
                Finished?.Invoke(this, EventArgs.Empty);
            }

            _captions.Apply(Settings);
            _captions.Show(_listening.Step == ListenStep.Starting ? Strings.ListenStarting : Strings.Listening, _listening.Said, _listening.Saying);
            ShowStage(_captions, CaptionStage.SizeFor(Settings));
        }
        else if (Stage?.View == _captions)
        {
            End();
            if (_listening.Step != ListenStep.Off)
            {
                // Opens the card again, which says what went wrong.
                Called?.Invoke(this, EventArgs.Empty);
            }
        }
    }

    private void ShowStage(FrameworkElement view, Size size)
    {
        var stage = new NotchStage(view, size, Settings.IsPrivate);
        if (stage != Stage)
        {
            Stage = stage;
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }
}
