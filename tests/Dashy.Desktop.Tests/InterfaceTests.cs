using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.VisualTree;
using Dashy.App.Hosting;
using Dashy.Core.Calendar;
using Dashy.Core.Focus;
using Dashy.Core.Notch;
using Dashy.Core.Platform;
using Dashy.Core.Settings;
using Dashy.Core.Shelf;
using Dashy.Desktop.Integration;
using Dashy.Desktop.Modules;
using Dashy.Desktop.Settings;
using Dashy.Desktop.Shell;

namespace Dashy.Desktop.Tests;

public sealed class InterfaceTests(HeadlessApp app) : IClassFixture<HeadlessApp>
{
    private static readonly MonitorInfo Monitor = new("a", "A", true, new(0, 0, 1000, 800), new(0, 30, 1000, 770), 1);

    [Fact]
    public Task Draws_the_open_notch_with_every_module() => app.Run(() =>
    {
        var (window, modules) = Open();
        foreach (var module in modules)
        {
            window.Modules.Select(module.Kind);
            using var frame = window.CaptureRenderedFrame();
            Assert.Equal(new PixelSize(624, 200), frame!.PixelSize);
            Assert.Contains(module.View, window.GetVisualDescendants());
        }

        window.Close();
    });

    [Fact]
    public Task The_window_grows_at_once_and_shrinks_later() => app.Run(() =>
    {
        var (window, _) = Open();

        window.ShowState(NotchState.Rest);

        Assert.Equal(624, window.Width);
        window.Close();
    });

    [Fact]
    public Task Typing_a_task_adds_it_and_escape_ends_the_typing() => app.Run(() =>
    {
        var (window, _) = Open();
        var typing = new List<bool>();
        window.TypingChanged += (_, isTyping) => typing.Add(isTyping);
        var box = window.GetVisualDescendants().OfType<TextBox>().Single();

        box.Focus();
        window.KeyTextInput("Write tests");
        window.KeyPress(Key.Enter, RawInputModifiers.None, PhysicalKey.Enter, null);
        window.KeyPress(Key.Escape, RawInputModifiers.None, PhysicalKey.Escape, null);
        Avalonia.Threading.Dispatcher.UIThread.RunJobs();

        Assert.True(string.IsNullOrEmpty(box.Text));
        Assert.Equal("Write tests", app.FileFor<TaskData>("tasks.json").Load().Items.Single().Text);
        Assert.Equal([true, false], typing);
        window.Close();
    });

    [Fact]
    public Task Dragging_an_empty_area_moves_the_notch() => app.Run(() =>
    {
        var (window, _) = Open(NotchState.Rest);
        double? moved = null;
        window.Moved += (_, position) => moved = position;

        window.MouseDown(new Point(72, 16), MouseButton.Left);
        window.MouseMove(new Point(192, 16));
        window.MouseUp(new Point(192, 16), MouseButton.Left);

        Assert.NotNull(moved);
        Assert.InRange(moved.Value, 0.55, 1);
        window.Close();
    });

    [Fact]
    public Task Settings_change_the_theme_and_connect_a_calendar() => app.Run(() =>
    {
        var store = new SettingsStore(Path.Combine(app.Folder, "settings.json"), TimeProvider.System);
        var session = new SettingsSession(new AppSettings(), store, new NoShortcuts(), new LoginItem(Path.Combine(app.Folder, "login"), "x"), app.Log());
        using var calendar = NewCalendar();
        using var signIn = new SignInSession(calendar, _ => false, app.Log());
        var window = new SettingsWindow(session, [Monitor], calendar, signIn);
        window.Show();

        Find<ListBox>(window, "ThemeList").SelectedIndex = (int)CardTheme.Ocean;
        Find<TextBox>(window, "CalendarBox").Text = "not an address";
        Click(Find<Button>(window, "SaveButton"));
        Assert.True(Find<TextBlock>(window, "Message").IsVisible);
        Find<TextBox>(window, "CalendarBox").Text = "https://example.com/a.ics";
        Click(Find<Button>(window, "SaveButton"));

        Assert.Equal(CardTheme.Ocean, store.Load().Value.Theme);
        Assert.True(calendar.IsConnected);
        Assert.False(Find<TextBlock>(window, "Message").IsVisible);
        window.Close();
    });

    [Fact]
    public Task The_calendar_offers_to_join_a_meeting() => app.Run(() =>
    {
        var link = new Uri("https://meet.google.com/abc-defg-hij");
        var now = DateTimeOffset.UtcNow;
        var view = new CalendarView();
        Uri? joined = null;
        view.JoinRequested += (_, address) => joined = address;
        var window = new Window { Content = view };
        window.Show();

        view.Show(new CalendarStatus([EventAt(now.AddMinutes(20), link)], now, HasFailed: false, 0), isConnected: true, now);
        window.CaptureRenderedFrame()?.Dispose();
        Click(window.GetVisualDescendants().OfType<Button>().Single(b => b.IsEffectivelyVisible && b.DataContext is EventRow));

        Assert.Equal(link, joined);
        window.Close();
    });

    [Fact]
    public Task The_mascot_shows_the_calendar_when_it_is_clicked() => app.Run(() =>
    {
        var (window, modules) = Open();
        var mascot = window.GetVisualDescendants().OfType<Dashy.Desktop.Panel.MascotView>().Single();

        foreach (var (module, tab) in modules.Zip(window.GetVisualDescendants().OfType<RadioButton>().Where(b => b.Classes.Contains("tab"))))
        {
            tab.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
            Assert.Equal(module.Kind == ModuleKind.Calendar, mascot.Shown == MascotMood.Calendar);
            if (module.Kind == ModuleKind.Calendar)
            {
                break;
            }
        }

        Assert.Equal(MascotMood.Calendar, mascot.Shown);
        window.Close();
    });

    [Fact]
    public Task An_update_covers_every_module_until_it_is_over() => app.Run(() =>
    {
        var (window, modules) = Open();
        var update = new TextBlock { Text = "Update" };

        window.Modules.Cover(update);
        window.Modules.Select(modules[^1].Kind);
        window.CaptureRenderedFrame()?.Dispose();
        Assert.Contains(update, window.GetVisualDescendants());
        Assert.DoesNotContain(window.GetVisualDescendants(), v => modules.Any(m => m.View == v));
        Assert.All(window.GetVisualDescendants().OfType<RadioButton>(), tab => Assert.False(tab.IsEffectivelyEnabled));

        window.Modules.Cover(null);
        window.CaptureRenderedFrame()?.Dispose();
        Assert.Contains(modules[^1].View, window.GetVisualDescendants());
        window.Close();
    });

    [Theory]
    [InlineData("/Applications/Dashy.app/Contents/MacOS/Dashy.Desktop", "/Applications/Dashy.app")]
    [InlineData("/Users/ana/Applications/Dashy.app/Contents/MacOS/Dashy.Desktop", "/Users/ana/Applications/Dashy.app")]
    [InlineData("/Volumes/Dashy/Dashy.app/Contents/MacOS/Dashy.Desktop", null)]
    public void Knows_which_mac_app_to_replace(string program, string? expected) =>
        Assert.Equal(expected, MacInstaller.AppOf(program, "/Users/ana"));

    [Theory]
    [InlineData(NotchState.Rest, 428, 30)]
    [InlineData(NotchState.Open, 188, 30)]
    internal void Goes_below_the_menu_bar(NotchState state, int x, int y) =>
        Assert.Equal(new PixelPoint(x, y), NotchLayout.PlaceOf(Monitor, NotchLayout.SizeOf(state), 0.5));

    [Fact]
    public Task Every_theme_gives_every_color() => app.Run(() =>
    {
        foreach (var theme in Enum.GetValues<CardTheme>())
        {
            var resources = new ResourceDictionary();
            Palette.Apply(theme, resources);
            Assert.Equal(7, resources.Count);
            Assert.All(resources.Values, brush => Assert.Equal(255, ((ISolidColorBrush)brush!).Color.A));
        }
    });

    [Fact]
    public Task The_outline_fills_its_box() => app.Run(() =>
        Assert.Equal(new Rect(0, 0, 624, 200), NotchShape.Create(624, 200).Bounds));

    private static CalendarEvent EventAt(DateTimeOffset start, Uri link) => new("Planning", start, start.AddHours(1), false, link);

    private static T Find<T>(Window window, string name)
        where T : Control => window.GetVisualDescendants().OfType<T>().Single(c => c.Name == name);

    private static void Click(Button button) => button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

    private CalendarSession NewCalendar() => new(
        new PrivateFile(Path.Combine(app.Folder, "calendar.dat")), new CalendarDownloader(new HttpClientHandler()), null, TimeProvider.System, app.Log());

    private (NotchWindow Window, IReadOnlyList<Panel.INotchModule> Modules) Open(NotchState state = NotchState.Open)
    {
        File.Delete(Path.Combine(app.Folder, "tasks.json"));
        Palette.Apply(CardTheme.Classic, Application.Current!.Resources);
        IReadOnlyList<Panel.INotchModule> modules =
        [
            new FocusModule(app.FileFor<FocusState>("timer.json"), app.FileFor<TaskData>("tasks.json"), () => { }, TimeProvider.System),
            new CalendarModule(NewCalendar(), _ => true),
            new ShelfModule(app.FileFor<ShelfData>("shelf.json")),
        ];
        var window = new NotchWindow();
        foreach (var module in modules)
        {
            window.Modules.Add(module);
        }

        window.Show();
        window.PlaceOn(Monitor, 0.5);
        window.ShowState(state);
        window.ShowTime(DateTime.Now);
        window.CaptureRenderedFrame()?.Dispose();
        return (window, modules);
    }
}
