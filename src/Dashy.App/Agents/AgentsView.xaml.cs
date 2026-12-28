using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using Dashy.Core.Agents;

namespace Dashy.App.Agents;

/// <summary>A request that waits for the user, or else the list of sessions.</summary>
internal sealed partial class AgentsView : UserControl
{
    /// <summary>A request shows up by itself, so a click meant for something else must not answer it.</summary>
    private static readonly TimeSpan ReadingTime = TimeSpan.FromMilliseconds(800);

    private readonly DispatcherTimer _reading = new() { Interval = ReadingTime };
    private AgentCall? _shown;
    private IReadOnlyList<AgentCall> _calls = [];

    public AgentsView()
    {
        InitializeComponent();
        AllowButton.Click += (_, _) => Answered?.Invoke(this, AgentAnswer.Allow);
        DenyButton.Click += (_, _) => Answered?.Invoke(this, AgentAnswer.Deny);
        ThereButton.Click += (_, _) => Answered?.Invoke(this, AgentAnswer.None);
        ConnectButton.Click += (_, _) => ConnectRequested?.Invoke(this, EventArgs.Empty);
        DetailArea.ScrollChanged += (_, _) => ShowButtons();
        Ask.LayoutChanged += (_, _) => Arrange();
        _reading.Tick += (_, _) =>
        {
            _reading.Stop();
            ShowButtons();
        };
    }

    public event EventHandler<AgentAnswer>? Answered;

    public event EventHandler<AgentSession>? OpenRequested;

    public event EventHandler? ConnectRequested;

    /// <param name="hasConnection">Asked only when there is nothing else to show, since it reads files.</param>
    public void Show(IReadOnlyList<AgentCall> calls, IReadOnlyList<AgentSession> sessions, DateTimeOffset now, Func<bool> hasConnection)
    {
        _calls = calls;
        SessionArea.Visibility = VisibleIf(sessions.Count > 0);
        MessageArea.Visibility = VisibleIf(calls.Count == 0 && sessions.Count == 0);
        Arrange();
        Sessions.ItemsSource = sessions.Select(s => new AgentRow(s, now)).ToList();
        if (MessageArea.Visibility == Visibility.Visible)
        {
            var isConnected = hasConnection();
            MessageText.Text = isConnected ? Strings.AgentsEmpty : Strings.AgentsConnectHint;
            ConnectButton.Visibility = VisibleIf(!isConnected);
        }

        ShowProblem(null);
    }

    public void ShowMeters(IReadOnlyList<AgentMeter> meters) => Meters.ItemsSource = meters;

    public void ShowProblem(string? problem)
    {
        ProblemText.Text = problem;
        ProblemText.Visibility = VisibleIf(problem is not null);
    }

    private static Visibility VisibleIf(bool condition) => condition ? Visibility.Visible : Visibility.Collapsed;

    /// <summary>A request takes the whole module, but never from under what the user is typing.</summary>
    private void Arrange()
    {
        var isCalling = _calls.Count > 0 && !Ask.IsTyping;
        CallArea.Visibility = VisibleIf(isCalling);
        Ask.Visibility = VisibleIf(!isCalling);
        Rest.Visibility = VisibleIf(!isCalling && !Ask.IsExpanded);
        AskRow.Height = Ask.IsExpanded ? new GridLength(1, GridUnitType.Star) : GridLength.Auto;
        RestRow.Height = Ask.IsExpanded ? new GridLength(0) : new GridLength(1, GridUnitType.Star);
        Ask.ShowWaiting(_calls.Count > 0 ? AgentText.Waiting(_calls.Count) : null);
        ShowCall(isCalling ? _calls : []);
    }

    private void ShowCall(IReadOnlyList<AgentCall> calls)
    {
        CallCount.Text = AgentText.Waiting(calls.Count);
        CallCount.Visibility = VisibleIf(calls.Count > 1);
        var call = calls.Count > 0 ? calls[0] : null;
        if (call?.Id == _shown?.Id)
        {
            return;
        }

        _shown = call;
        _reading.Stop();
        if (call is not null)
        {
            CallTitle.Text = AgentText.TitleOf(call);
            CallProject.Text = call.Session.Project;
            CallProject.ToolTip = AgentRequest.Reveal(call.Session.Folder);
            DetailText.Text = call.Request.Detail;
            AllowButton.Visibility = DenyButton.Visibility = VisibleIf(call.Request.CanDecide);
            DetailArea.ScrollToTop();
            _reading.Start();
        }

        ShowButtons();
    }

    /// <summary>Allowing asks for the whole request to have been in sight.</summary>
    private void ShowButtons()
    {
        var isAtEnd = DetailArea.VerticalOffset >= DetailArea.ScrollableHeight - 1;
        MoreText.Visibility = isAtEnd ? Visibility.Hidden : Visibility.Visible;
        DenyButton.IsEnabled = ThereButton.IsEnabled = !_reading.IsEnabled;
        AllowButton.IsEnabled = !_reading.IsEnabled && isAtEnd;
    }

    private void OnSessionClicked(object sender, RoutedEventArgs e) =>
        OpenRequested?.Invoke(this, ((AgentRow)((FrameworkElement)sender).DataContext).Session);
}
