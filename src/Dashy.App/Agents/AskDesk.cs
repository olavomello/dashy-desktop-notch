using System.Runtime.InteropServices;
using System.Windows;
using Dashy.App.Hosting;
using Dashy.App.Shell;
using Dashy.Windows;
using Dashy.Windows.Agents;

namespace Dashy.App.Agents;

/// <summary>Connects the question field with the agents, the clipboard, the browser and the window in front.</summary>
internal sealed class AskDesk
{
    private readonly AskView _view;
    private readonly AgentQuestion _question;
    private readonly ErrorLog _log;
    private bool _isUnread;
    private bool _isTakingPicture;
    private (bool HasActivity, bool IsUnread) _shownActivity;

    public AskDesk(AskView view, AgentQuestion question, ErrorLog log)
    {
        (_view, _question, _log) = (view, question, log);
        view.Asked += (_, request) => Ask(request);
        view.PictureRequested += (_, _) => TakePicture();
        view.StopRequested += (_, _) => question.Stop();
        view.ClearRequested += (_, _) => question.Clear();
        view.ReportRequested += (_, _) =>
        {
            if (!Browser.Open(Strings.ReportPage, log))
            {
                view.ShowNotice(Strings.AskNoReport);
            }
        };
        view.CopyRequested += (_, _) => view.ShowNotice(Copy(question.Answer) ? Strings.AskCopied : Strings.AskBusy);
        view.Finished += (_, _) => Finished?.Invoke(this, EventArgs.Empty);
        view.IsVisibleChanged += (_, _) => OnVisibleChanged();
        question.Changed += (_, _) => OnQuestionChanged();
        view.ShowTargets(AskTarget.All(AgentChat.IsAvailable));
    }

    /// <summary>The user is done typing.</summary>
    public event EventHandler? Finished;

    /// <summary>Raised when <see cref="HasActivity"/> changes.</summary>
    public event EventHandler? Changed;

    /// <summary>An answer is on its way, or was not seen yet.</summary>
    public bool HasActivity => _question.State == QuestionState.Answering || _isUnread;

    public string Activity => !_isUnread ? Strings.AskAnswering : _question.State == QuestionState.Failed ? Strings.AskNoAnswer : Strings.AskReady;

    private void Ask(AskRequest request)
    {
        if (request.Target.Agent is { } agent)
        {
            _ = _question.AskAsync(agent, request.Question, request.Picture?.Jpeg);
        }
        else if (!Copy(request.Question))
        {
            _view.ShowNotice(Strings.AskBusy);
            return;
        }
        else if (!Browser.Open(request.Target.Site!, _log))
        {
            _view.ShowNotice(Strings.AskNoBrowser);
            return;
        }
        else
        {
            _view.Reset();
        }

        Finished?.Invoke(this, EventArgs.Empty);
    }

    private async void TakePicture()
    {
        if (_isTakingPicture)
        {
            return;
        }

        _isTakingPicture = true;
        try
        {
            // Away from the interface, since it waits for the other app to draw.
            var picture = await Task.Run(() => WindowPicture.TakeFront() is { } taken ? AskPicture.From(taken) : null);
            if (picture is null)
            {
                _view.ShowNotice(Strings.AskNoWindow);
            }
            else
            {
                _view.ShowPicture(picture);
            }
        }
        catch (Exception e) when (e is ExternalException or OutOfMemoryException or NotSupportedException or ArgumentException)
        {
            _log.Write("picture of window", e);
            _view.ShowNotice(Strings.AskNoWindow);
        }
        finally
        {
            _isTakingPicture = false;
        }
    }

    private bool Copy(string text)
    {
        try
        {
            Clipboard.SetDataObject(text, copy: true);
            return true;
        }
        catch (ExternalException e)
        {
            _log.Write("copy", e);
            return false;
        }
    }

    private void OnQuestionChanged()
    {
        _isUnread = !_view.IsVisible && _question.State is (QuestionState.Answered or QuestionState.Failed);
        _view.ShowQuestion(_question.State, _question.Question, _question.Answer, _question.Problem);
        if (_shownActivity != (HasActivity, _isUnread))
        {
            _shownActivity = (HasActivity, _isUnread);
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }

    private void OnVisibleChanged()
    {
        if (!_view.IsVisible)
        {
            return;
        }

        _view.ShowTargets(AskTarget.All(AgentChat.IsAvailable));
        if (_isUnread)
        {
            _isUnread = false;
            _shownActivity = (HasActivity, _isUnread);
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }
}
