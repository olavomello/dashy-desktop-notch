using System.IO;
using Dashy.App.Captions;
using Dashy.App.Hosting;
using Dashy.Core.Prompter;

namespace Dashy.App.Prompter;

/// <summary>What the teleprompter and the captions do, whatever draws them. Used from the UI thread.</summary>
internal sealed class PrompterSession : IDisposable
{
    private static readonly TimeSpan SaveAfter = TimeSpan.FromSeconds(1);

    private readonly DataFile<PrompterData> _file;
    private readonly SettingsSession _settings;
    private readonly ListenSession _listening;
    private readonly ListenTexts _texts;
    private readonly Func<string, string> _readRichText;
    private readonly TimeProvider _time;
    private readonly ErrorLog _log;
    private bool _isUnsaved;
    private bool _notesListening;
    private int _edit;
    private int _opening;

    /// <param name="readRichText">Takes the text out of rich text, which each system does in its own way.</param>
    public PrompterSession(
        DataFile<PrompterData> file, SettingsSession settings, ListenSession listening, ListenTexts texts, Func<string, string> readRichText, TimeProvider time, ErrorLog log)
    {
        (_file, _settings, _listening, _texts, _readRichText, _time, _log) = (file, settings, listening, texts, readRichText, time, log);
        Text = file.Load().Text;
        Script = Script.Parse(Text);
        _listening.CanStart = () => Reading is null;
        _listening.Changed += OnListeningChanged;
        _settings.Changed += OnListeningChanged;
        NoteListening();
    }

    public event EventHandler? Changed;

    /// <summary>The card has something to say, so the notch should open on it.</summary>
    public event EventHandler? Called;

    /// <summary>Reading needs no keyboard, so it goes back to the app the user was in.</summary>
    public event EventHandler? Finished;

    public string Text { get; private set; }

    public Script Script { get; private set; }

    /// <summary>Not null while the script fills the notch.</summary>
    public ScriptReading? Reading { get; private set; }

    /// <summary>True while the captions fill the notch.</summary>
    public bool ShowsCaptions { get; private set; }

    /// <summary>What the card says at the bottom. Null when there is nothing to say.</summary>
    public string? Note { get; private set; }

    public PrompterSettings Settings => _settings.Current.Prompter;

    /// <summary>What the button for captions does now.</summary>
    public string ListenAction => ListenText.ActionOf(_listening.Step);

    public string CaptionStatus => _listening.Step == ListenStep.Starting ? Strings.ListenStarting
        : Said.Length + Saying.Length == 0 ? _texts.Quiet : Strings.Listening;

    public string Said => _listening.Said;

    public string Saying => _listening.Saying;

    public void Take(string text)
    {
        if (text == Text)
        {
            return;
        }

        (Text, Script, Note) = (text, Script.Parse(text), null);
        _isUnsaved = true;
        SaveLater();
        Tell();
    }

    /// <summary>Takes the text of a file, off this thread since it may be large or far away.</summary>
    public async Task OpenAsync(string path)
    {
        var opening = ++_opening;
        try
        {
            Say(Strings.PrompterOpening);
            var text = await Task.Run(() => ScriptFile.Read(path, _readRichText));
            if (opening == _opening)
            {
                Take(text);
                Say(text.Length == 0 ? Strings.PrompterNoText : null);
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or InvalidDataException or NotSupportedException)
        {
            _log.Write("open script", e);
            if (opening == _opening)
            {
                Say(ScriptFile.CanRead(path) ? Strings.PrompterUnreadable : Strings.PrompterWrongKind);
            }
        }
    }

    public void Start()
    {
        if (Script.Words.Count == 0)
        {
            return;
        }

        Finished?.Invoke(this, EventArgs.Empty);
        Reading = new ScriptReading(Script, Settings.Pace, TimeSpan.FromSeconds(Settings.Countdown), _time);
        Tell();
    }

    /// <summary>Ends what fills the notch.</summary>
    public void End()
    {
        if (ShowsCaptions)
        {
            _listening.Stop();
            return;
        }

        Reading = null;
        Tell();
    }

    public void ChangePace(int change) => _settings.ChangePrompter(p => p with { Pace = p.Pace + change });

    /// <summary>Goes one step on with the captions: the download, or listening itself.</summary>
    public Task ListenAsync() => _listening.PressAsync(_settings.Current.Captions);

    public void Dispose()
    {
        _edit++;
        _opening++;
        Save();
        _listening.Changed -= OnListeningChanged;
        _settings.Changed -= OnListeningChanged;
    }

    /// <summary>Waits for a pause in the typing.</summary>
    private async void SaveLater()
    {
        var edit = ++_edit;
        await Task.Delay(SaveAfter, _time);
        if (edit == _edit)
        {
            Save();
        }
    }

    private void Save()
    {
        if (_isUnsaved)
        {
            _isUnsaved = false;
            _file.Save(new PrompterData { Text = Text });
        }
    }

    private void Say(string? note)
    {
        Note = note;
        Tell();
    }

    private void OnListeningChanged(object? sender, EventArgs e)
    {
        NoteListening();
        var isListening = _listening.Step is ListenStep.Starting or ListenStep.Listening;
        var hasFailed = ShowsCaptions && !isListening && _listening.Step != ListenStep.Off;
        if (isListening && !ShowsCaptions)
        {
            Reading = null;
            Finished?.Invoke(this, EventArgs.Empty);
        }

        ShowsCaptions = isListening;
        Tell();
        if (hasFailed)
        {
            Called?.Invoke(this, EventArgs.Empty);
        }
    }

    private void NoteListening()
    {
        var missing = ListenText.Megabytes(_listening.MissingFor(_settings.Current.Captions));
        if (ListenText.NoteOf(_listening.Step, missing, _listening.Progress, _texts) is { } note)
        {
            (_notesListening, Note) = (true, note);
        }
        else if (_notesListening)
        {
            (_notesListening, Note) = (false, null);
        }
    }

    private void Tell() => Changed?.Invoke(this, EventArgs.Empty);
}
