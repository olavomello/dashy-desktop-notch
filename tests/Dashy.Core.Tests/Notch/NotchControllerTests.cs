using Dashy.Core.Notch;
using Dashy.Core.Platform;

namespace Dashy.Core.Tests.Notch;

public sealed class NotchControllerTests : IDisposable
{
    private readonly ManualTime _time = new();
    private readonly NotchController _controller;

    public NotchControllerTests() => _controller = new NotchController(_time);

    public void Dispose() => _controller.Dispose();

    private void OpenByPointer()
    {
        _controller.PointerEntered();
        _time.Advance(150);
    }

    [Fact]
    public void Opens_only_after_the_pointer_rests()
    {
        _controller.PointerEntered();
        _time.Advance(149);
        Assert.Equal(NotchState.Rest, _controller.State);

        _time.Advance(1);
        Assert.Equal(NotchState.Open, _controller.State);
    }

    [Fact]
    public void Presenting_stays_over_everything_and_closes_at_the_end()
    {
        OpenByPointer();
        _controller.SetPresenting(true);
        _controller.PointerLeft();
        _controller.SetCoverage(WindowCoverage.Fullscreen);
        _controller.SetAlert(true);
        _time.Advance(1000);
        Assert.Equal(NotchState.Presenting, _controller.State);

        _controller.SetAlert(false);
        _controller.SetCoverage(WindowCoverage.None);
        _controller.SetPresenting(false);
        Assert.Equal(NotchState.Rest, _controller.State);
    }

    [Fact]
    public void An_alert_opens_it_until_the_user_visits_it()
    {
        _controller.SetAlert(true);
        Assert.Equal(NotchState.Open, _controller.State);

        _controller.PointerEntered();
        _controller.PointerLeft();
        _time.Advance(1000);
        Assert.Equal(NotchState.Open, _controller.State);

        OpenByPointer();
        _controller.PointerLeft();
        Assert.Equal(NotchState.Open, _controller.State);
        _time.Advance(300);
        Assert.Equal(NotchState.Rest, _controller.State);
    }

    [Fact]
    public void An_alert_that_ends_closes_it_unless_the_pointer_is_there()
    {
        _controller.SetAlert(true);
        _controller.SetAlert(false);
        Assert.Equal(NotchState.Rest, _controller.State);

        _controller.SetAlert(true);
        OpenByPointer();
        _controller.SetAlert(false);
        Assert.Equal(NotchState.Open, _controller.State);
    }

    [Fact]
    public void An_alert_can_be_closed_by_the_shortcut_and_stays_hidden_over_fullscreen()
    {
        _controller.SetAlert(true);
        _controller.ToggleByShortcut();
        Assert.Equal(NotchState.Rest, _controller.State);

        _controller.SetCoverage(WindowCoverage.Fullscreen);
        _controller.SetAlert(true);
        Assert.Equal(NotchState.Hidden, _controller.State);
    }

    [Fact]
    public void A_brief_pass_does_not_open_it()
    {
        _controller.PointerEntered();
        _time.Advance(100);
        _controller.PointerLeft();
        _time.Advance(1000);

        Assert.Equal(NotchState.Rest, _controller.State);
    }

    [Fact]
    public void Coming_back_in_time_keeps_it_open()
    {
        OpenByPointer();
        _controller.PointerLeft();
        _time.Advance(299);
        _controller.PointerEntered();
        _time.Advance(1000);

        Assert.Equal(NotchState.Open, _controller.State);
    }

    [Fact]
    public void Closes_after_the_pointer_leaves()
    {
        OpenByPointer();
        _controller.PointerLeft();
        _time.Advance(300);

        Assert.Equal(NotchState.Rest, _controller.State);
    }

    [Fact]
    public void The_shortcut_opens_and_closes_even_over_fullscreen()
    {
        _controller.SetCoverage(WindowCoverage.Fullscreen);
        Assert.Equal(NotchState.Hidden, _controller.State);

        _controller.ToggleByShortcut();
        Assert.Equal(NotchState.Open, _controller.State);

        _controller.ToggleByShortcut();
        Assert.Equal(NotchState.Hidden, _controller.State);
    }

    [Fact]
    public void The_shortcut_closes_what_the_pointer_opened()
    {
        OpenByPointer();
        _controller.ToggleByShortcut();

        Assert.Equal(NotchState.Rest, _controller.State);
    }

    [Fact]
    public void Leaving_closes_what_the_shortcut_opened()
    {
        _controller.ToggleByShortcut();
        OpenByPointer();
        _controller.PointerLeft();
        Assert.Equal(NotchState.Open, _controller.State);

        _time.Advance(300);
        Assert.Equal(NotchState.Rest, _controller.State);
    }

    [Fact]
    public void Going_fullscreen_hides_a_notch_opened_by_the_pointer()
    {
        OpenByPointer();
        _controller.SetCoverage(WindowCoverage.Fullscreen);

        Assert.Equal(NotchState.Hidden, _controller.State);
    }

    [Fact]
    public void Reports_only_real_changes()
    {
        var changes = 0;
        _controller.StateChanged += (_, _) => changes++;

        _controller.SetActivity(true);
        _controller.SetActivity(true);
        _controller.SetReceivingFile(true);
        _controller.SetReceivingFile(false);

        Assert.Equal(3, changes);
        Assert.Equal(NotchState.Activity, _controller.State);
    }

    [Fact]
    public void Stays_open_while_typing_until_the_shortcut_closes_it()
    {
        OpenByPointer();
        _controller.SetEditing(true);
        _controller.PointerLeft();
        _time.Advance(1000);
        Assert.Equal(NotchState.Open, _controller.State);

        _controller.ToggleByShortcut();
        Assert.Equal(NotchState.Rest, _controller.State);
    }

    [Fact]
    public void Closes_when_typing_ends_away_from_the_pointer()
    {
        OpenByPointer();
        _controller.SetEditing(true);
        _controller.PointerLeft();
        _time.Advance(1000);
        _controller.SetEditing(false);

        Assert.Equal(NotchState.Rest, _controller.State);
    }

    [Fact]
    public void Stays_open_for_a_moment_after_a_drop()
    {
        _controller.SetReceivingFile(true);
        _controller.FileDropped();
        _time.Advance(1999);
        Assert.Equal(NotchState.Open, _controller.State);

        _time.Advance(1);
        Assert.Equal(NotchState.Rest, _controller.State);
    }

    [Fact]
    public void The_pointer_keeps_it_open_after_a_drop()
    {
        _controller.SetReceivingFile(true);
        _controller.FileDropped();
        _controller.PointerEntered();
        _time.Advance(5000);

        Assert.Equal(NotchState.Open, _controller.State);
    }

    [Fact]
    public void Dragging_does_not_open_it()
    {
        _controller.PointerEntered();
        _time.Advance(100);
        _controller.DragStarted();
        _time.Advance(1000);

        Assert.Equal(NotchState.Rest, _controller.State);
    }
}
