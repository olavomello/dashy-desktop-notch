using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;

namespace Dashy.App.Agents;

/// <summary>What the user wants to ask, to whom, and with which picture.</summary>
internal sealed record AskRequest(AskTarget Target, string Question, AskPicture? Picture);

/// <summary>The question field. With something in it, or an answer, it takes the whole module.</summary>
internal sealed partial class AskView : UserControl
{
    private AskTarget? _target;
    private AskPicture? _picture;
    private string? _notice;
    private QuestionState _state;

    public AskView()
    {
        InitializeComponent();
        QuestionBox.TextChanged += (_, _) => Refresh(clearsNotice: true);
        QuestionBox.PreviewKeyDown += OnQuestionKeyDown;
        QuestionBox.IsKeyboardFocusedChanged += (_, _) => Refresh(clearsNotice: false);
        SendButton.Click += (_, _) => Send();
        PictureButton.Click += (_, _) => PictureRequested?.Invoke(this, EventArgs.Empty);
        RemoveButton.Click += (_, _) => ShowPicture(null);
        CancelButton.Click += (_, _) =>
        {
            Reset();
            Finished?.Invoke(this, EventArgs.Empty);
        };
        StopButton.Click += (_, _) => StopRequested?.Invoke(this, EventArgs.Empty);
        CopyButton.Click += (_, _) => CopyRequested?.Invoke(this, EventArgs.Empty);
        ReportButton.Click += (_, _) => ReportRequested?.Invoke(this, EventArgs.Empty);
        NewButton.Click += (_, _) =>
        {
            // After a failure the question comes back, to send it again.
            if (_state != QuestionState.Failed)
            {
                Reset();
            }

            ClearRequested?.Invoke(this, EventArgs.Empty);
        };
        ShowQuestion(QuestionState.None, "", "", "");
    }

    public event EventHandler<AskRequest>? Asked;

    public event EventHandler? PictureRequested;

    public event EventHandler? StopRequested;

    public event EventHandler? CopyRequested;

    /// <summary>The user wants to tell that an answer is not appropriate. The Microsoft Store asks for a way to do it.</summary>
    public event EventHandler? ReportRequested;

    public event EventHandler? ClearRequested;

    /// <summary>The user is done typing.</summary>
    public event EventHandler? Finished;

    /// <summary>Raised when <see cref="IsExpanded"/> or <see cref="IsTyping"/> may have changed.</summary>
    public event EventHandler? LayoutChanged;

    public bool IsTyping => QuestionBox.IsKeyboardFocused;

    public bool IsExpanded => _state != QuestionState.None || IsTyping || QuestionBox.Text.Length > 0 || _picture is not null || _notice is not null;

    /// <summary>Keeps the chosen one when it is still there.</summary>
    public void ShowTargets(IReadOnlyList<AskTarget> targets)
    {
        if (Targets.ItemsSource is IReadOnlyList<AskTarget> shown && shown.SequenceEqual(targets))
        {
            return;
        }

        _target = targets.Contains(_target) ? _target : targets[0];
        Targets.ItemsSource = targets;
        Refresh(clearsNotice: false);
    }

    public void ShowPicture(AskPicture? picture)
    {
        _picture = picture;
        Picture.Source = LargePicture.Source = picture?.Preview;
        PictureTitle.Text = picture?.Title;
        Refresh(clearsNotice: true);
    }

    /// <summary>Tells how something the user just did went.</summary>
    public void ShowNotice(string notice)
    {
        _notice = notice;
        AnswerNote.Text = notice;
        Refresh(clearsNotice: false);
    }

    /// <param name="waiting">Requests of agents that show up as soon as the user stops typing. Null when there are none.</param>
    public void ShowWaiting(string? waiting)
    {
        WaitingNote.Text = waiting;
        WaitingNote.Visibility = VisibleIf(waiting is not null);
    }

    public void ShowQuestion(QuestionState state, string question, string answer, string problem)
    {
        var isNew = state != _state;
        _state = state;
        WritingArea.Visibility = VisibleIf(state == QuestionState.None);
        AnswerArea.Visibility = VisibleIf(state != QuestionState.None);
        AskedText.Text = question;
        AnswerText.Text = answer.Length > 0 ? answer : state == QuestionState.Failed ? problem : "";
        StopButton.Visibility = VisibleIf(state == QuestionState.Answering);
        NewButton.Visibility = VisibleIf(state != QuestionState.Answering);
        NewButton.Content = state == QuestionState.Failed ? Strings.AskBack : Strings.AskNew;
        CopyButton.Visibility = ReportButton.Visibility = VisibleIf(state != QuestionState.Answering && answer.Length > 0);
        if (isNew)
        {
            _notice = null;
            AnswerFrom.Text = _target?.Name;
            AnswerScroll.ScrollToTop();
            AnswerNote.Text = state switch
            {
                QuestionState.Answering => Strings.AskAnswering,
                QuestionState.Failed => problem.Length > 0 ? AgentText.Format(Strings.AskRefused, _target?.Name ?? "") : Strings.AskFailed,
                _ => "",
            };
        }

        Refresh(clearsNotice: false);
    }

    public void Reset()
    {
        QuestionBox.Clear();
        ShowPicture(null);
    }

    private static Visibility VisibleIf(bool condition) => condition ? Visibility.Visible : Visibility.Collapsed;

    private void Refresh(bool clearsNotice)
    {
        if (clearsNotice)
        {
            _notice = null;
        }

        var isForSite = _target?.Site is not null;
        var name = _target?.Name ?? "";
        Hint.Text = AgentText.Format(Strings.AskHint, name);
        Hint.Visibility = VisibleIf(QuestionBox.Text.Length == 0);
        AutomationProperties.SetName(QuestionBox, Hint.Text);
        SendButton.IsEnabled = !string.IsNullOrWhiteSpace(QuestionBox.Text);
        PictureButton.IsEnabled = !isForSite;
        PictureFrame.Visibility = PictureLine.Visibility = VisibleIf(_picture is not null);
        Note.Text = _notice ?? AgentText.Format(
            isForSite ? (_picture is null ? Strings.AskSiteNote : Strings.AskSitePictureNote) : _picture is null ? Strings.AskNote : Strings.AskPictureNote, name);
        Options.Visibility = VisibleIf(IsExpanded);
        LayoutChanged?.Invoke(this, EventArgs.Empty);
    }

    private void Send()
    {
        if (_target is { } target && QuestionBox.Text.Trim() is { Length: > 0 } question)
        {
            Asked?.Invoke(this, new AskRequest(target, question, target.Site is null ? _picture : null));
        }
    }

    private void OnQuestionKeyDown(object sender, KeyEventArgs e)
    {
        // Shift+Enter starts a new line.
        if (e.Key == Key.Enter && Keyboard.Modifiers == ModifierKeys.None)
        {
            e.Handled = true;
            Send();
        }
    }

    private void OnTargetLoaded(object sender, RoutedEventArgs e) =>
        ((RadioButton)sender).IsChecked = ((RadioButton)sender).DataContext.Equals(_target);

    private void OnTargetChosen(object sender, RoutedEventArgs e)
    {
        _target = (AskTarget)((RadioButton)sender).DataContext;
        Refresh(clearsNotice: true);
    }
}
