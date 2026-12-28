using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using Dashy.App.Agents;

namespace Dashy.App.Tests.Agents;

public sealed class AskViewTests
{
    [Fact]
    public void An_answer_can_be_reported()
    {
        var (whileAnswering, whenAnswered, reports) = (Visibility.Visible, Visibility.Collapsed, 0);
        Exception? error = null;
        var thread = new Thread(() => error = Record.Exception(() =>
        {
            var view = new AskView();
            var button = (Button)view.FindName("ReportButton");
            view.ReportRequested += (_, _) => reports++;
            view.ShowQuestion(QuestionState.Answering, "Why?", "Bec", "");
            whileAnswering = button.Visibility;
            view.ShowQuestion(QuestionState.Answered, "Why?", "Because.", "");
            whenAnswered = button.Visibility;
            button.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
        }));
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();

        Assert.Null(error);
        Assert.Equal((Visibility.Collapsed, Visibility.Visible, 1), (whileAnswering, whenAnswered, reports));
    }
}
