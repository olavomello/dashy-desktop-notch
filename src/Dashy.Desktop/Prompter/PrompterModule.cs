using Avalonia.Controls;
using Avalonia.Platform.Storage;
using Dashy.App;
using Dashy.App.Captions;
using Dashy.App.Hosting;
using Dashy.App.Prompter;
using Dashy.Core.Notch;
using Dashy.Core.Prompter;
using Dashy.Desktop.Captions;
using Dashy.Desktop.Panel;
using Dashy.Desktop.Shell;

namespace Dashy.Desktop.Prompter;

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
        _session = new PrompterSession(file, settings, listening, Texts.Listening, RichText.Read, time, log);
        _view.TextChanged += (_, text) => _session.Take(text);
        _view.OpenRequested += (_, _) => Choose();
        _view.StartRequested += (_, _) => _session.Start();
        _view.SettingsRequested += (_, _) => SettingsRequested?.Invoke(this, EventArgs.Empty);
        _view.ListenRequested += (_, _) => _ = _session.ListenAsync();
        _stage.Ended += (_, _) => _session.End();
        _stage.PaceRequested += (_, change) => _session.ChangePace(change);
        _captions.Ended += (_, _) => _session.End();
        _session.Changed += (_, _) => Show();
        _session.Called += (_, _) => Called?.Invoke(this, EventArgs.Empty);
        Show();
    }

    public event EventHandler? Changed;

    public event EventHandler? Called;

    public event EventHandler? SettingsRequested;

    public event EventHandler<MascotMood>? Reacted
    {
        add { }
        remove { }
    }

    public ModuleKind Kind => ModuleKind.Prompter;

    public string Name => Strings.Prompter;

    public IconKind Icon => IconKind.Script;

    public Control View => _view;

    public NotchStage? Stage { get; private set; }

    public Task OpenAsync(string path) => _session.OpenAsync(path);

    public void Dispose()
    {
        _session.Dispose();
        _stage.Show(null, _session.Settings);
    }

    private async void Choose()
    {
        if (_isChoosing || TopLevel.GetTopLevel(_view) is not { } window)
        {
            return;
        }

        _isChoosing = true;
        var chosen = await window.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = Strings.PrompterOpenTitle,
            FileTypeFilter = [new FilePickerFileType(Strings.PrompterFiles) { Patterns = [.. ScriptFile.Extensions.Select(e => $"*{e}")] }],
        });
        _isChoosing = false;
        if (chosen is [var file] && file.TryGetLocalPath() is { } path)
        {
            await OpenAsync(path);
        }

        // The dialog took the pointer away, which closed the notch.
        Called?.Invoke(this, EventArgs.Empty);
    }

    private void Show()
    {
        var settings = _session.Settings;
        _view.Show(_session);
        _stage.Show(_session.Reading, settings);
        _captions.Show(_session);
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
