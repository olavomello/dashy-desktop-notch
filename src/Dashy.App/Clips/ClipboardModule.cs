using System.ComponentModel;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using Dashy.App.Hosting;
using Dashy.App.Panel;
using Dashy.App.Shell;
using Dashy.Core.Clips;
using Dashy.Core.Notch;

namespace Dashy.App.Clips;

/// <summary>What was copied lately, ready to be used again.</summary>
internal sealed class ClipboardModule : INotchModule
{
    private readonly SettingsSession _session;
    private readonly PinnedClips _pins;
    private readonly ErrorLog _log;
    private readonly Action<string> _warn;
    private readonly ClipHistory _history;
    private readonly ClipboardView _view;
    private ClipboardWatcher? _watcher;
    private uint _ownVersion;
    private bool _hasWarned;

    public ClipboardModule(SettingsSession session, PinnedClips pins, ErrorLog log, Action<string> warn)
    {
        (_session, _pins, _log, _warn) = (session, pins, log, warn);
        _history = new ClipHistory(pins.Load());
        _view = new ClipboardView(_history);
        _view.CopyRequested += (_, card) => Copy(card);
        _view.KeepToggled += (_, _) => ToggleKeeping();
        _view.SearchToggled += (_, _) => Changed?.Invoke(this, EventArgs.Empty);
        _history.Changed += (_, _) => SavePins();
        Watch(session.Current.KeepsCopies);
    }

    public event EventHandler? Changed;

    public event EventHandler? Finished;

    public ModuleKind Kind => ModuleKind.Clipboard;

    public string Name => Strings.Clipboard;

    public string Glyph => "\uF0E3";

    public FrameworkElement View => _view;

    public FrameworkElement? ActivityView => null;

    public bool IsAvailable => true;

    public bool HasActivity => false;

    public bool HasFailed { get; private set; }

    public MascotMood? Mood => _view.IsSearching ? MascotMood.Searching : null;

    public void Dispose()
    {
        _watcher?.Dispose();
        _watcher = null;
    }

    private void ToggleKeeping()
    {
        if (_session.SetKeepsCopies(!_session.Current.KeepsCopies) is { } problem)
        {
            _warn(problem);
        }

        Watch(_session.Current.KeepsCopies);
    }

    private void Watch(bool isKeeping)
    {
        Dispose();
        try
        {
            _watcher = isKeeping ? new ClipboardWatcher(OnCopied) : null;
        }
        catch (Win32Exception e)
        {
            HasFailed = true;
            _log.Write("watch clipboard", e);
        }

        if (!isKeeping)
        {
            _history.SetCurrent(null);
        }

        _view.ShowKeeping(isKeeping);
    }

    /// <exception cref="ExternalException">Another app is using the clipboard.</exception>
    private void OnCopied()
    {
        var version = ClipboardWatcher.CurrentVersion();
        if (version != _ownVersion && Clipboard.GetDataObject() is { } data)
        {
            Keep(ClipData.Read(data, DateTimeOffset.UtcNow), version);
        }
    }

    private async void Keep(Func<Clip?>? prepare, uint version)
    {
        var watcher = _watcher;
        var clip = prepare is null ? null : await Task.Run(prepare);
        if (watcher != _watcher)
        {
            return; // The user stopped it while an image was being prepared.
        }

        if (clip is not null)
        {
            _history.Add(clip);
        }

        if (clip is null || version != ClipboardWatcher.CurrentVersion())
        {
            _history.SetCurrent(null);
        }
    }

    private void Copy(ClipCard card)
    {
        try
        {
            Clipboard.SetDataObject(ClipData.Write(card.Clip), copy: true);
            _ownVersion = ClipboardWatcher.CurrentVersion();
            _history.SetCurrent(card.Clip.Id);
            card.Notify(Strings.ClipCopied);
            Finished?.Invoke(this, EventArgs.Empty);
        }
        catch (ExternalException e)
        {
            _log.Write("copy", e);
            card.Notify(Strings.ClipBusy);
        }
    }

    private void SavePins()
    {
        try
        {
            _pins.Save(_history.Items);
            _hasWarned = false;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            _log.Write("save pinned", e);
            if (!_hasWarned)
            {
                _hasWarned = true;
                _warn($"{Strings.Clipboard}: {Strings.DataNotSaved}");
            }
        }
    }
}
