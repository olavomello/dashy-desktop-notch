using System.Windows;
using System.Windows.Controls;
using Dashy.App.Hosting;
using Dashy.Core.Calendar;

namespace Dashy.App.Modules;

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

    public void Show(CalendarStatus status, bool hasLink, DateTimeOffset now)
    {
        var zone = TimeZoneInfo.Local;
        var rows = Agenda.Upcoming(status.Events, now)
            .Take(MaxShown)
            .Select(e => new Row(
                e.Title.Length > 0 ? e.Title : Strings.EventUntitled, EventText.Details(e, now, zone), EventText.Time(e, zone), e.JoinLink))
            .ToList();
        if (Events.ItemsSource is not List<Row> shown || !shown.SequenceEqual(rows))
        {
            Events.ItemsSource = rows;
        }

        var isLoading = hasLink && status.UpdatedAt is null && !status.HasFailed;
        MessageText.Text = !hasLink ? Strings.CalendarNotConnected
            : isLoading ? Strings.CalendarLoading
            : status.UpdatedAt is null ? Strings.CalendarUnreachable
            : Strings.CalendarEmpty;
        ConnectButton.Visibility = VisibleIf(!hasLink);
        MessageArea.Visibility = VisibleIf(rows.Count == 0);
        EventArea.Visibility = VisibleIf(rows.Count > 0);
        ProblemText.Text = status.UpdatedAt is null ? null : EventText.Problem(status, now);
        ProblemText.Visibility = VisibleIf(!string.IsNullOrEmpty(ProblemText.Text));
    }

    private static Visibility VisibleIf(bool condition) => condition ? Visibility.Visible : Visibility.Collapsed;

    private void OnJoinClicked(object sender, RoutedEventArgs e)
    {
        if (((FrameworkElement)sender).DataContext is Row { JoinLink: { } link })
        {
            JoinRequested?.Invoke(this, link);
        }
    }

    private sealed record Row(string Title, string Details, string Time, Uri? JoinLink);
}
