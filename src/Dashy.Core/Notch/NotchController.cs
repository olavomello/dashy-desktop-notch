using Dashy.Core.Platform;

namespace Dashy.Core.Notch;

/// <summary>Collects what happens around the notch and says which state to draw. Call it from one thread.</summary>
public sealed class NotchController : IDisposable
{
    private readonly HoverIntent _hover;
    private NotchInputs _inputs = new();

    public NotchController(TimeProvider time)
    {
        _hover = new HoverIntent(time);
        _hover.Changed += OnHoverChanged;
    }

    public event EventHandler? StateChanged;

    public NotchState State { get; private set; } = NotchState.Rest;

    public bool IsPresenting => _inputs.IsPresenting;

    public bool IsEditing => _inputs.IsEditing;

    public void PointerEntered() => _hover.PointerEntered();

    public void PointerLeft()
    {
        // The user saw what it opened for and left. A quick pass on the way to somewhere else does not count.
        if (_inputs.IsAlerting && _hover.IsActive)
        {
            Update(_inputs with { IsAlerting = false, IsOpenedByPointer = true });
        }

        // Opened by shortcut and then visited: leaving closes it like any other visit.
        if (_inputs.IsOpenedByShortcut)
        {
            Update(_inputs with { IsOpenedByShortcut = false, IsOpenedByPointer = _hover.IsActive });
        }

        _hover.PointerLeft();
    }

    /// <summary>The user is moving the notch, so a closed one stays closed.</summary>
    public void DragStarted() => _hover.Ignore();

    /// <summary>Opens the notch, or closes it when it is already open.</summary>
    public void ToggleByShortcut()
    {
        var open = State is not (NotchState.Open or NotchState.Receiving);
        _hover.Reset();
        Update(_inputs with { IsOpenedByShortcut = open, IsOpenedByPointer = false, IsEditing = false, IsAlerting = false });
    }

    /// <summary>Opens by itself until the user visits it or the reason is gone. Never over a fullscreen app.</summary>
    public void SetAlert(bool isAlerting) => Update(_inputs with { IsAlerting = isAlerting });

    public void SetCoverage(WindowCoverage coverage) => Update(_inputs with { Coverage = coverage });

    public void SetActivity(bool hasActivity) => Update(_inputs with { HasActivity = hasActivity });

    public void SetReceivingFile(bool isReceiving) => Update(_inputs with { IsReceivingFile = isReceiving });

    /// <summary>Keeps the notch open for a moment, so the user sees where the file went.</summary>
    public void FileDropped()
    {
        _hover.Hold();
        Update(_inputs with { IsReceivingFile = false, IsOpenedByPointer = true });
    }

    /// <summary>Gives the whole notch to one module. Afterwards it is closed, like before.</summary>
    public void SetPresenting(bool isPresenting)
    {
        if (isPresenting != _inputs.IsPresenting)
        {
            _hover.Reset();
            Update(_inputs with { IsPresenting = isPresenting, IsOpenedByPointer = false, IsOpenedByShortcut = false, IsEditing = false });
        }
    }

    public void SetEditing(bool isEditing) => Update(_inputs with { IsEditing = isEditing });

    public void Dispose()
    {
        _hover.Changed -= OnHoverChanged;
        _hover.Dispose();
    }

    private void OnHoverChanged(object? sender, EventArgs e) =>
        Update(_inputs with { IsOpenedByPointer = _hover.IsActive });

    private void Update(NotchInputs inputs)
    {
        _inputs = inputs;
        var state = NotchStateResolver.Resolve(inputs);
        if (state == State)
        {
            return;
        }

        State = state;
        StateChanged?.Invoke(this, EventArgs.Empty);
    }
}
