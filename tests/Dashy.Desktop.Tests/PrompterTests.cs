using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Dashy.App;
using Dashy.App.Captions;
using Dashy.App.Hosting;
using Dashy.Core.Captions;
using Dashy.Core.Prompter;
using Dashy.Core.Settings;
using Dashy.Core.Notch;
using Dashy.Desktop.Captions;
using Dashy.Desktop.Hosting;
using Dashy.Desktop.Integration;
using Dashy.Desktop.Panel;
using Dashy.Desktop.Prompter;
using Dashy.Desktop.Settings;
using Dashy.Desktop.Shell;

namespace Dashy.Desktop.Tests;

public sealed class PrompterTests : IClassFixture<HeadlessApp>, IDisposable
{
    private const string Talk = "Good morning, everyone. Thank you for coming today.\nThis is the second paragraph, with some more words to read aloud.";
    private readonly string _folder = Directory.CreateTempSubdirectory("dashy-tests-").FullName;
    private readonly HeadlessApp _app;
    private readonly SettingsSession _settings;
    private ListenSession? _listening;

    public PrompterTests(HeadlessApp app)
    {
        _app = app;
        _settings = new SettingsSession(
            new AppSettings(), new SettingsStore(Path.Combine(_folder, "settings.json"), TimeProvider.System), new NoShortcuts(), new LoginItem(Path.Combine(_folder, "login"), "x"), app.Log());
        File.Delete(Path.Combine(app.Folder, "prompter.json"));
    }

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    [Fact]
    public Task Fills_the_notch_while_it_is_read_and_goes_back_afterwards() => _app.Run(() =>
    {
        var (module, window, host) = Open();
        Box(module).Text = Talk;
        _settings.ChangePrompter(p => p with { Countdown = 0 });

        Click(module.View, "StartButton");
        Draw(window);
        var stage = Assert.IsType<PrompterStage>(module.Stage!.View);
        Assert.Equal(module.Stage.Size, new Size(window.Width, window.Height));
        Assert.Equal("Good", Named<TextBlock>(stage, "MarkText").Text);

        _settings.ChangePrompter(p => p with { TextSize = PrompterSettings.LargestText, Lines = PrompterSettings.MostLines });
        Draw(window);
        Assert.Equal(module.Stage.Size, new Size(window.Width, window.Height));
        Assert.True(window.Width <= NotchLayout.Largest.Width && window.Height <= NotchLayout.Largest.Height);

        Click(stage, "EndButton");
        Assert.Null(module.Stage);
        Assert.Equal(NotchLayout.SizeOf(NotchState.Open).Width, Named<NotchBody>(window, "Body").GetBaseValue(Layoutable.WidthProperty).Value);
        host.Dispose();
    });

    [Fact]
    public Task Goes_to_the_word_that_is_clicked_or_scrolled_to() => _app.Run(() =>
    {
        var (module, window, host) = Open();
        Box(module).Text = Talk;
        Click(module.View, "StartButton");
        Draw(window);
        var stage = (PrompterStage)module.Stage!.View;
        var text = Named<TextBlock>(stage, "ScriptText");
        var mark = Named<TextBlock>(stage, "MarkText");
        var place = text.TextLayout.HitTestTextPosition(Talk.IndexOf("second", StringComparison.Ordinal) + 2);

        window.MouseDown(text.TranslatePoint(new Point(place.X + text.Padding.Left + 2, place.Y + 8), window)!.Value, MouseButton.Left);
        Assert.Equal("second", mark.Text);

        // Small turns of a touchpad count as one only when they add up.
        var over = Named<Canvas>(stage, "Screen").TranslatePoint(new Point(100, 20), window)!.Value;
        window.MouseWheel(over, new Vector(0, 0.5));
        Assert.Equal("second", mark.Text);
        window.MouseWheel(over, new Vector(0, 0.5));
        Assert.Equal("for", mark.Text);
        host.Dispose();
    });

    [Fact]
    public Task Keeps_the_text_and_the_speed_for_the_next_time() => _app.Run(() =>
    {
        var (module, _, host) = Open();
        Box(module).Text = Talk;
        Click(module.View, "StartButton");
        var before = _settings.Current.Prompter.Pace;
        Click(module.Stage!.View, "FasterButton");
        host.Dispose();
        module.Dispose();

        using var next = NewModule();
        Assert.Equal(Talk, Box(next).Text);
        Assert.Equal(before + PrompterSettings.PaceStep, _settings.Current.Prompter.Pace);
    });

    [Theory]
    [InlineData("talk.txt", "Good morning.", "Good morning.", null)]
    [InlineData("talk.rtf", @"{\rtf1\ansi Good \b morning\b0 .}", "Good morning.", null)]
    [InlineData("talk.doc", "x", "before", Strings.PrompterWrongKind)]
    [InlineData("talk.docx", "not a document", "before", Strings.PrompterUnreadable)]
    public Task Reads_files_and_says_when_it_cannot(string name, string content, string expected, string? note) => _app.Run(async () =>
    {
        var path = Path.Combine(_folder, name);
        await File.WriteAllTextAsync(path, content);
        using var module = NewModule();
        Box(module).Text = "before";

        await module.OpenAsync(path);

        Assert.Equal(expected, Box(module).Text);
        Assert.Equal(note, Named<TextBlock>(module.View, "Note").Text);
    });

    [Fact]
    public Task Captions_fill_the_notch_and_say_what_went_wrong() => _app.Run(async () =>
    {
        var (module, window, host) = Open();
        await _listening!.PressAsync(new());
        Assert.Equal(Strings.ListenDownload, Named<Button>(module.View, "ListenButton").Content);
        Assert.Null(module.Stage);

        await File.WriteAllTextAsync(Path.Combine(_folder, SpeechModel.Voice.FileName), "");
        await File.WriteAllTextAsync(Path.Combine(_folder, SpeechModel.Of(SpeechModelKind.Fast).FileName), "");
        var wasShown = false;
        module.Changed += (_, _) => wasShown |= module.Stage?.View is CaptionStage;
        await _listening.PressAsync(new());

        Assert.True(wasShown);
        Assert.Null(module.Stage);
        Assert.Equal(Texts.Listening.CannotRun, Named<TextBlock>(module.View, "Note").Text);
        Assert.Equal(ModuleKind.Prompter, window.Modules.Shown);
        host.Dispose();
    });

    [Fact]
    public Task Settings_change_the_teleprompter_and_the_captions() => _app.Run(() =>
    {
        using var calendar = new CalendarSession(
            new PrivateFile(Path.Combine(_folder, "calendar.dat")), new CalendarDownloader(new HttpClientHandler()), null, TimeProvider.System, _app.Log());
        using var signIn = new SignInSession(calendar, _ => false, _app.Log());
        var window = new SettingsWindow(_settings, [], calendar, signIn);
        window.Show();
        Draw(window);

        Named<Slider>(Named<SliderRow>(window, "LinesRow"), "Bar").Value = 6;
        var mirror = Named<CheckBox>(window, "MirrorBox");
        mirror.IsChecked = true;
        mirror.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Named<ComboBox>(window, "LanguageBox").SelectedIndex = 1;
        Named<ComboBox>(window, "ModelBox").SelectedIndex = 1;

        Assert.Equal((6, true), (_settings.Current.Prompter.Lines, _settings.Current.Prompter.IsMirrored));
        Assert.Equal((SpeechLanguage.All[0].Code, SpeechModelKind.Accurate), (_settings.Current.Captions.Language, _settings.Current.Captions.Model));
        window.Close();
    });

    private static T Named<T>(Visual place, string name)
        where T : Control => place.GetVisualDescendants().OfType<T>().FirstOrDefault(c => c.Name == name) ?? ((Control)place).FindControl<T>(name)!;

    private static TextBox Box(PrompterModule module) => Named<TextBox>(module.View, "ScriptBox");

    private static void Click(Control place, string name) => Named<Button>(place, name).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

    private static void Draw(Window window)
    {
        Dispatcher.UIThread.RunJobs();
        window.CaptureRenderedFrame()?.Dispose();
    }

    private (PrompterModule Module, NotchWindow Window, NotchHost Host) Open()
    {
        Palette.Apply(CardTheme.Classic, Application.Current!.Resources);
        var (module, window) = (NewModule(), new NotchWindow());
        var host = new NotchHost(window, _settings, new INotchModule[] { module });
        host.Call();
        window.Modules.Select(ModuleKind.Prompter);
        Draw(window);
        return (module, window, host);
    }

    private PrompterModule NewModule()
    {
        var models = new SpeechModels(new HttpClientHandler(), _folder);
        _listening = new ListenSession(models, new ListenParts(_ => throw new DllNotFoundException(), _ => throw new IOException()), TimeProvider.System, _app.Log());
        return new PrompterModule(_app.FileFor<PrompterData>("prompter.json"), _settings, _listening, TimeProvider.System, _app.Log());
    }
}
