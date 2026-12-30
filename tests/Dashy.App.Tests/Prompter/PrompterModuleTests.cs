using System.IO;
using System.Net.Http;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Threading;
using Dashy.App.Captions;
using Dashy.App.Hosting;
using Dashy.App.Prompter;
using Dashy.Core.Captions;
using Dashy.Core.Platform;
using Dashy.Core.Prompter;
using Dashy.Core.Settings;
using Dashy.Core.Storage;

namespace Dashy.App.Tests.Prompter;

public sealed class PrompterModuleTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("dashy-tests-").FullName;
    private readonly ErrorLog _log;
    private readonly SettingsSession _session;
    private ListenSession? _listening;

    public PrompterModuleTests()
    {
        _log = new ErrorLog(Path.Combine(_folder, "log"));
        _session = new SettingsSession(new AppSettings(), new SettingsStore(Path.Combine(_folder, "settings.json"), TimeProvider.System), new NoShortcuts(), new NoStartup(), _log);
    }

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    [Fact]
    public void Takes_the_whole_notch_only_while_there_is_something_to_read() => OnWindowThread(() =>
    {
        using var module = NewModule();
        module.Start();
        Assert.Null(module.Stage);

        Script(module).Text = "Good morning, everyone.";
        var isKeyboardFree = false;
        module.Finished += (_, _) => isKeyboardFree = true;
        module.Start();
        Assert.True(isKeyboardFree);
        Assert.NotNull(module.Stage);
        Assert.True(module.Stage.IsPrivate);

        module.End();
        Assert.Null(module.Stage);
    });

    [Fact]
    public void Keeps_the_text_for_the_next_time() => OnWindowThread(() =>
    {
        using (var module = NewModule())
        {
            Script(module).Text = "Good morning, everyone.";
        }

        using var next = NewModule();
        Assert.Equal("Good morning, everyone.", Script(next).Text);
    });

    [Fact]
    public void Changes_in_the_settings_show_while_reading() => OnWindowThread(() =>
    {
        using var module = NewModule();
        Script(module).Text = "Good morning, everyone.";
        module.Start();
        var before = module.Stage!;

        _session.ChangePrompter(p => p with { Lines = p.Lines + 1, IsPrivate = false });

        Assert.True(module.Stage!.Size.Height > before.Size.Height);
        Assert.False(module.Stage.IsPrivate);
    });

    [Fact]
    public void The_speed_chosen_while_reading_is_kept_in_the_settings() => OnWindowThread(() =>
    {
        using var module = NewModule();
        Script(module).Text = "Good morning, everyone.";
        module.Start();
        var faster = (Button)((PrompterStage)module.Stage!.View).FindName("FasterButton");
        var before = _session.Current.Prompter.Pace;

        faster.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));

        Assert.Equal(before + PrompterSettings.PaceStep, _session.Current.Prompter.Pace);
    });

    [Theory]
    [InlineData("talk.txt", "Good morning.", "Good morning.", null)]
    [InlineData("talk.rtf", @"{\rtf1\ansi Good \b morning\b0 .}", "Good morning.", null)]
    [InlineData("talk.doc", "x", "before", Strings.PrompterWrongKind)]
    [InlineData("talk.docx", "not a document", "before", Strings.PrompterUnreadable)]
    public void Reads_files_and_says_when_it_cannot(string name, string content, string expected, string? note) => OnWindowThread(async () =>
    {
        var path = Path.Combine(_folder, name);
        await File.WriteAllTextAsync(path, content);
        using var module = NewModule();
        Script(module).Text = "before";

        await module.OpenAsync(path);

        Assert.Equal(expected, Script(module).Text.Trim());
        Assert.Equal(note ?? "", ((TextBlock)View(module).FindName("Note")).Text);
    });

    [Fact]
    public void Captions_fill_the_notch_and_say_what_went_wrong() => OnWindowThread(async () =>
    {
        using var module = NewModule();
        var listen = (Button)View(module).FindName("ListenButton");
        await _listening!.PressAsync(new());
        Assert.Equal(Strings.ListenDownload, listen.Content);
        Assert.Null(module.Stage);

        await File.WriteAllTextAsync(Path.Combine(_folder, SpeechModel.Voice.FileName), "");
        await File.WriteAllTextAsync(Path.Combine(_folder, SpeechModel.Of(SpeechModelKind.Fast).FileName), "");
        var (wasShown, isCalled) = (false, false);
        module.Changed += (_, _) => wasShown |= module.Stage?.View is CaptionStage;
        module.Called += (_, _) => isCalled = true;
        await _listening.PressAsync(new());

        Assert.True(wasShown && isCalled);
        Assert.Null(module.Stage);
        Assert.Equal(Strings.ListenCannotRun, ((TextBlock)View(module).FindName("Note")).Text);
    });

    [Fact]
    public void Every_choice_fits_in_the_window()
    {
        var size = PrompterStage.SizeFor(new PrompterSettings { TextSize = PrompterSettings.LargestText, Lines = PrompterSettings.MostLines });

        Assert.True(size.Width <= Dashy.App.Shell.NotchLayout.Largest.Width && size.Height <= Dashy.App.Shell.NotchLayout.Largest.Height);
    }

    private static PrompterView View(PrompterModule module) => (PrompterView)module.View;

    private static TextBox Script(PrompterModule module) => (TextBox)View(module).FindName("ScriptBox");

    private PrompterModule NewModule()
    {
        var store = new JsonStore<PrompterData>(Path.Combine(_folder, "prompter.json"), TimeProvider.System, data => data.Sanitize());
        var models = new SpeechModels(new HttpClientHandler(), _folder);
        _listening = new ListenSession(models, new ListenParts(_ => throw new DllNotFoundException(), _ => throw new IOException()), TimeProvider.System, _log);
        return new PrompterModule(new DataFile<PrompterData>(store, Strings.Prompter, _log, _ => { }), _session, _listening, TimeProvider.System, _log);
    }

    private static void OnWindowThread(Action test) => OnWindowThread(() =>
    {
        test();
        return Task.CompletedTask;
    });

    private static void OnWindowThread(Func<Task> test)
    {
        Exception? error = null;
        var thread = new Thread(() =>
        {
            SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext());
            var frame = new DispatcherFrame();
            Run();
            Dispatcher.PushFrame(frame);

            async void Run()
            {
                error = await Record.ExceptionAsync(test);
                frame.Continue = false;
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        Assert.Null(error);
    }

    private sealed class NoShortcuts : IGlobalShortcutService
    {
        public event EventHandler? Pressed
        {
            add { }
            remove { }
        }

        public bool TryRegister(Shortcut shortcut) => true;

        public void Unregister()
        {
        }

        public void Dispose()
        {
        }
    }

    private sealed class NoStartup : IStartupService
    {
        public bool IsEnabled => false;

        public void SetEnabled(bool isEnabled)
        {
        }
    }
}
