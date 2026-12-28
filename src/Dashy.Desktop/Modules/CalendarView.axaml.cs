using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Dashy.App;
using Dashy.App.Hosting;
using Dashy.App.Modules;
using Dashy.Core.Calendar;

namespace Dashy.Desktop.Modules;

/// <summary>One event as shown in the list.</summary>
internal sealed record EventRow(string Title, string Details, string Time, Uri? JoinLink);

internal sealed partial class CalendarView : UserControl
{
    private const int MaxShown = 30;

    public CalendarView()
    {
        InitializeComponent();
        ConnectButton.Click += (_, _) => ConnectRequested?.Invoke(this, EventArgs.Empty);
    }

    public event EventHandler? ConnectRequested;

    public event EventHandler<Uri>? JoinRequested;

    public void Show(CalendarStatus status, bool isConnected, DateTimeOffset now)
    {
        var zone = TimeZoneInfo.Local;
        var rows = Agenda.Upcoming(status.Events, now)
            .Take(MaxShown)
            .Select(e => new EventRow(
                e.Title.Length > 0 ? e.Title : Strings.EventUntitled, EventText.Details(e, now, zone), EventText.Time(e, zone), e.JoinLink))
            .ToList();
        if (Events.ItemsSource is not List<EventRow> shown || !shown.SequenceEqual(rows))
        {
            Events.ItemsSource = rows;
        }

        var isLoading = isConnected && status.UpdatedAt is null && !status.HasFailed;
        MessageText.Text = !isConnected ? Strings.CalendarNotConnected
            : isLoading ? Strings.CalendarLoading
            : status.NeedsSignIn ? Strings.CalendarSignInExpired
            : status.UpdatedAt is null ? Strings.CalendarUnreachable
            : Strings.CalendarEmpty;
        ConnectButton.IsVisible = !isConnected || status.NeedsSignIn;
        MessageArea.IsVisible = rows.Count == 0 || status.NeedsSignIn;
        EventArea.IsVisible = rows.Count > 0 && !status.NeedsSignIn;
        ProblemText.Text = status.UpdatedAt is null || status.NeedsSignIn ? null : EventText.Problem(status, now);
        ProblemText.IsVisible = !string.IsNullOrEmpty(ProblemText.Text);
    }

    private void OnJoinClicked(object? sender, RoutedEventArgs e)
    {
        if (((StyledElement)sender!).DataContext is EventRow { JoinLink: { } link })
        {
            JoinRequested?.Invoke(this, link);
        }
    }
}
