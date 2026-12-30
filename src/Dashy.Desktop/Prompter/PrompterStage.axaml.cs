using System.Globalization;
using System.Text;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.Transformation;
using Avalonia.Threading;
using Dashy.App;
using Dashy.App.Prompter;
using Dashy.Core.Prompter;
using Dashy.Desktop.Shell;

namespace Dashy.Desktop.Prompter;

/// <summary>The script while it is read: the word of the moment always on the same line, close to the camera.</summary>
internal sealed partial class PrompterStage : UserControl
{
    private const double MarkPadding = 3;
    private const int WordsPerTurn = 6;

    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromMilliseconds(50) };

    /// <summary>Where each word starts in the text.</summary>
    private readonly List<int> _offsets = [];
    private ScriptReading? _reading;
    private PrompterSettings _settings = new();
    private int _shownWord = -1;
    private double _shownTop = -1;
    private double _turns;

    public PrompterStage()
    {
        InitializeComponent();
        _timer.Tick += (_, _) => Follow();
        ToggleButton.Click += (_, _) => Toggle();
        RestartButton.Click += (_, _) => GoTo(0);
        SlowerButton.Click += (_, _) => PaceRequested?.Invoke(this, -PrompterSettings.PaceStep);
        FasterButton.Click += (_, _) => PaceRequested?.Invoke(this, PrompterSettings.PaceStep);
        EndButton.Click += (_, _) => Ended?.Invoke(this, EventArgs.Empty);
        ScriptText.PointerPressed += OnTextPressed;
        Screen.PointerWheelChanged += OnWheel;
        Screen.SizeChanged += (_, _) => Relayout();
    }

    public event EventHandler<int>? PaceRequested;

    public event EventHandler? Ended;

    /// <summary>What the notch needs to show the chosen number of lines.</summary>
    public static Size SizeFor(PrompterSettings settings) => new(StageLayout.WidthFor(settings), StageLayout.ScriptHeightFor(settings));

    /// <summary>Follows a reading, or nothing. Changes made in the settings show at once.</summary>
    public void Show(ScriptReading? reading, PrompterSettings settings)
    {
        if (reading == _reading && settings == _settings)
        {
            return;
        }

        var isNew = reading != _reading;
        (_reading, _settings) = (reading, settings);
        _timer.IsEnabled = reading is not null;
        if (reading is null)
        {
            return;
        }

        if (isNew)
        {
            Write(reading.Script);
        }

        Apply(reading, settings);
    }

    public void Toggle()
    {
        _reading?.Toggle();
        Follow();
    }

    private void Apply(ScriptReading reading, PrompterSettings settings)
    {
        reading.Pace = settings.Pace;
        PaceText.Text = string.Format(CultureInfo.InvariantCulture, Strings.PrompterPace, settings.Pace);
        SlowerButton.IsEnabled = settings.Pace > PrompterSettings.SlowestPace;
        FasterButton.IsEnabled = settings.Pace < PrompterSettings.FastestPace;
        ScriptText.TextAlignment = settings.IsCentered ? TextAlignment.Center : TextAlignment.Left;
        (ScriptText.FontSize, MarkText.FontSize) = (settings.TextSize, settings.TextSize);
        (ScriptText.LineHeight, MarkText.LineHeight) = (settings.TextSize * StageLayout.LineRatio, settings.TextSize * StageLayout.LineRatio);
        Screen.RenderTransform = settings.IsMirrored ? new ScaleTransform(-1, 1) : null;
        Mark.IsVisible = settings.MarksWord;
        Relayout();
    }

    private void GoTo(int word)
    {
        _reading?.GoTo(word);
        Follow();
    }

    private void Write(Script script)
    {
        var text = new StringBuilder();
        _offsets.Clear();
        var paragraph = 0;
        foreach (var word in script.Words)
        {
            if (text.Length > 0)
            {
                text.Append(word.Paragraph == paragraph ? ' ' : '\n');
            }

            paragraph = word.Paragraph;
            _offsets.Add(text.Length);
            text.Append(word.Text);
        }

        ScriptText.Text = text.ToString();
    }

    private void Relayout()
    {
        (_shownWord, _shownTop) = (-1, -1);
        ScriptText.UpdateLayout();
        Follow();
    }

    private void Follow()
    {
        if (_reading is not { } reading)
        {
            return;
        }

        reading.Advance();
        LeftText.Text = reading.Step switch
        {
            ReadingStep.CountingDown => string.Format(CultureInfo.InvariantCulture, Strings.PrompterCountdown, reading.SecondsToStart),
            ReadingStep.Finished => Strings.PrompterFinished,
            _ => string.Format(CultureInfo.InvariantCulture, Strings.PrompterLeft, StageLayout.Clock(reading.Left)),
        };
        var isMoving = reading.Step is ReadingStep.Reading or ReadingStep.CountingDown;
        ToggleIcon.Kind = isMoving ? IconKind.Pause : IconKind.Play;
        var action = isMoving ? Strings.PrompterPause : Strings.PrompterPlay;
        ToolTip.SetTip(ToggleButton, action);
        AutomationProperties.SetName(ToggleButton, action);
        Bar.Width = Screen.Bounds.Width * reading.Progress;
        if (reading.Word != _shownWord && reading.Word >= 0 && Screen.Bounds.Width > 0)
        {
            ShowWord(reading.Word);
        }
    }

    private void ShowWord(int word)
    {
        _shownWord = word;
        MarkText.Text = _reading!.Script.Words[word].Text;
        var place = ScriptText.TextLayout.HitTestTextPosition(_offsets[word]);
        Canvas.SetLeft(Mark, place.X + ScriptText.Padding.Left - MarkPadding);
        var line = _settings.TextSize * StageLayout.LineRatio;
        var top = Math.Floor((place.Y / line) + 0.1) * line;
        Canvas.SetTop(Mark, top);
        ScrollTo(top - (_settings.Lines > PrompterSettings.FewestLines ? line : 0));
    }

    private void ScrollTo(double top)
    {
        top = Math.Max(top, 0);
        if (top == _shownTop)
        {
            return;
        }

        var transitions = Page.Transitions;
        if (_shownTop < 0)
        {
            Page.Transitions = null;
        }

        _shownTop = top;
        Page.RenderTransform = TransformOperations.Parse(string.Create(CultureInfo.InvariantCulture, $"translateY({-top}px)"));
        Page.Transitions = transitions;
    }

    private void OnTextPressed(object? sender, PointerPressedEventArgs e)
    {
        if (!e.GetCurrentPoint(ScriptText).Properties.IsLeftButtonPressed)
        {
            return;
        }

        e.Handled = true;
        var pressed = e.GetPosition(ScriptText) - new Point(ScriptText.Padding.Left, 0);
        var offset = ScriptText.TextLayout.HitTestPoint(pressed).TextPosition;
        GoTo(_offsets.FindLastIndex(o => o <= offset));
    }

    /// <summary>A touchpad sends many small turns, and a wheel whole ones.</summary>
    private void OnWheel(object? sender, PointerWheelEventArgs e)
    {
        e.Handled = true;
        _turns += e.Delta.Y;
        var whole = Math.Truncate(_turns);
        if (whole != 0 && _reading is { } reading)
        {
            _turns -= whole;
            GoTo(reading.Word - ((int)whole * WordsPerTurn));
        }
    }
}
