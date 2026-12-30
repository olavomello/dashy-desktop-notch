using System.IO;
using System.Windows;
using System.Windows.Documents;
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
    private readonly CaptionStage _captions = new();
    private readonly PrompterSession _session;
    private bool _isChoosing;

    public PrompterModule(DataFile<PrompterData> file, SettingsSession settings, ListenSession listening, TimeProvider time, ErrorLog log)
    {
        _session = new PrompterSession(file, settings, listening, ListenTexts.OfWindows, ReadRichText, time, log);
        _view.TextChanged += (_, text) => _session.Take(text);
        _view.OpenRequested += (_, _) => Choose();
        _view.StartRequested += (_, _) => Start();
        _view.SettingsRequested += (_, _) => SettingsRequested?.Invoke(this, EventArgs.Empty);
        _view.ListenRequested += (_, _) => _ = _session.ListenAsync();
        _stage.Ended += (_, _) => End();
        _stage.PaceRequested += (_, change) => _session.ChangePace(change);
        _captions.Ended += (_, _) => End();
        _session.Changed += (_, _) => Show();
        _session.Called += (_, _) => Called?.Invoke(this, EventArgs.Empty);
        _session.Finished += (_, _) => Finished?.Invoke(this, EventArgs.Empty);
        Show();
    }

    public event EventHandler? Changed;

    public event EventHandler? Called;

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

    /// <summary>Pauses or goes on with a script, and ends captions.</summary>
    public void PressShortcut()
    {
        if (_session.ShowsCaptions)
        {
            End();
        }
        else
        {
            _stage.Toggle();
        }
    }

    public Task OpenAsync(string path) => _session.OpenAsync(path);

    public void Dispose()
    {
        _session.Dispose();
        _stage.Show(null, _session.Settings);
    }

    internal void Start() => _session.Start();

    internal void End() => _session.End();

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

    private void Show()
    {
        var settings = _session.Settings;
        _view.Show(_session);
        _stage.Show(_session.Reading, settings);
        _captions.Apply(settings);
        _captions.Show(_session.CaptionStatus, _session.Said, _session.Saying);
        var stage = _session.ShowsCaptions ? new NotchStage(_captions, CaptionStage.SizeFor(settings), settings.IsPrivate)
            : _session.Reading is not null ? new NotchStage(_stage, PrompterStage.SizeFor(settings), settings.IsPrivate)
            : null;
        if (stage != Stage)
        {
            Stage = stage;
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }
}
