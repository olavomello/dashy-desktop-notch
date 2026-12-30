using System.IO;
using System.Security;
using Dashy.Core.Captions;
using Dashy.Core.Platform;
using Dashy.Core.Prompter;
using Dashy.Core.Settings;

namespace Dashy.App.Hosting;

/// <summary>Applies and saves settings changes. Each change returns a message for the user when something failed.</summary>
internal sealed class SettingsSession(
    AppSettings initial,
    SettingsStore store,
    IGlobalShortcutService shortcuts,
    IStartupService startup,
    ErrorLog log)
{
    public event EventHandler? Changed;

    public AppSettings Current { get; private set; } = initial;

    public bool IsStartupEnabled => startup.IsEnabled;

    public string? ChooseMonitor(string? monitorId) => Apply(Current with { MonitorId = monitorId });

    public string? MoveNotch(string monitorId, double position) => Apply(Current.WithPosition(monitorId, position));

    public string? ChooseTheme(CardTheme theme) => Apply(Current with { Theme = theme });

    public string? SetKeepsCopies(bool isKeeping) => Apply(Current with { KeepsCopies = isKeeping });

    /// <summary>Keeps it within what the teleprompter can do.</summary>
    public string? ChangePrompter(Func<PrompterSettings, PrompterSettings> change) => Apply(Current with { Prompter = change(Current.Prompter).Sanitize() });

    public string? ChangeCaptions(Func<CaptionSettings, CaptionSettings> change) => Apply(Current with { Captions = change(Current.Captions).Sanitize() });

    public string? ChangeShortcut(Shortcut shortcut)
    {
        if (shortcut.Modifiers == ShortcutModifiers.None)
        {
            return Strings.ShortcutNeedsModifier;
        }

        if (shortcut == Current.Shortcut)
        {
            return null;
        }

        return shortcuts.TryRegister(shortcut) ? Apply(Current with { Shortcut = shortcut }) : Strings.ShortcutTaken;
    }

    public string? SetStartup(bool enabled)
    {
        try
        {
            startup.SetEnabled(enabled);
            return null;
        }
        catch (StartupBlockedException)
        {
            return Strings.StartupBlocked;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or SecurityException)
        {
            log.Write("startup", e);
            return Strings.StartupFailed;
        }
    }

    private string? Apply(AppSettings settings)
    {
        Current = settings;
        Changed?.Invoke(this, EventArgs.Empty);
        try
        {
            store.Save(settings);
            return null;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            log.Write("save settings", e);
            return Strings.SaveFailed;
        }
    }
}
