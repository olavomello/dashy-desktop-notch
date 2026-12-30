using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using Dashy.Core.Prompter;

namespace Dashy.App.Prompter;

/// <summary>The script while it is read: the word of the moment always on the same line, close to the camera.</summary>
internal sealed partial class PrompterStage : UserControl
{
    public const double LineRatio = 1.4;
    private const double Frame = 63;
    private const double MarkPadding = 3;
    private const int WordsPerTurn = 6;
    private static readonly TimeSpan ScrollTime = TimeSpan.FromMilliseconds(350);

    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromMilliseconds(50) };
    private readonly List<(Run Run, int FirstWord)> _paragraphs = [];
    private readonly List<int> _offsets = [];
    private ScriptReading? _reading;
    private PrompterSettings _settings = new();
    private int _shownWord = -1;
    private double _shownTop = -1;

    public PrompterStage()
    {
        InitializeComponent();
        _timer.Tick += (_, _) => Follow();
        ToggleButton.Click += (_, _) => Toggle();
        RestartButton.Click += (_, _) => GoTo(0);
        SlowerButton.Click += (_, _) => PaceRequested?.Invoke(this, -PrompterSettings.PaceStep);
        FasterButton.Click += (_, _) => PaceRequested?.Invoke(this, PrompterSettings.PaceStep);
        EndButton.Click += (_, _) => Ended?.Invoke(this, EventArgs.Empty);
        ScriptText.MouseLeftButtonDown += OnTextPressed;
        Screen.MouseWheel += (_, e) => GoTo(_reading!.Word - (Math.Sign(e.Delta) * WordsPerTurn));
        Screen.SizeChanged += (_, _) => Relayout();
    }

    public event EventHandler<int>? PaceRequested;

    public event EventHandler? Ended;

    /// <summary>What the notch needs to show the chosen number of lines.</summary>
    public static Size SizeFor(PrompterSettings settings) =>
        new(WidthFor(settings), Math.Ceiling(settings.Lines * settings.TextSize * LineRatio) + Frame);

    public static double WidthFor(PrompterSettings settings) => Math.Clamp(440 + (settings.TextSize * 12), 640, 800);

    public static string Clock(TimeSpan time) => $"{(int)time.TotalMinutes}:{time.Seconds.ToString("00", CultureInfo.InvariantCulture)}";

    public void Start(ScriptReading reading, PrompterSettings settings)
    {
        _reading = reading;
        Write(reading.Script);
        Apply(settings);
        _timer.Start();
    }

    public void Stop()
    {
        _timer.Stop();
        _reading = null;
    }

    /// <summary>Changes made in the settings show at once.</summary>
    public void Apply(PrompterSettings settings)
    {
        if (_reading is null)
        {
            return;
        }

        _settings = settings;
        _reading.Pace = settings.Pace;
        PaceText.Text = string.Format(CultureInfo.InvariantCulture, Strings.PrompterPace, settings.Pace);
        SlowerButton.IsEnabled = settings.Pace > PrompterSettings.SlowestPace;
        FasterButton.IsEnabled = settings.Pace < PrompterSettings.FastestPace;
        ScriptText.TextAlignment = settings.IsCentered ? TextAlignment.Center : TextAlignment.Left;
        (ScriptText.FontSize, MarkText.FontSize) = (settings.TextSize, settings.TextSize);
        (ScriptText.LineHeight, MarkText.LineHeight) = (settings.TextSize * LineRatio, settings.TextSize * LineRatio);
        Screen.RenderTransform = settings.IsMirrored ? new ScaleTransform(-1, 1) : Transform.Identity;
        Mark.Visibility = settings.MarksWord ? Visibility.Visible : Visibility.Hidden;
        Relayout();
    }

    public void Toggle()
    {
        _reading?.Toggle();
        Follow();
    }

    private void GoTo(int word)
    {
        _reading?.GoTo(word);
        Follow();
    }

    /// <summary>One piece of text for each paragraph: one for each word would be slow in a long script.</summary>
    private void Write(Script script)
    {
        ScriptText.Inlines.Clear();
        _paragraphs.Clear();
        _offsets.Clear();
        foreach (var paragraph in script.Words.Select((word, index) => (word, index)).GroupBy(w => w.word.Paragraph))
        {
            var offset = 0;
            foreach (var (word, _) in paragraph)
            {
                _offsets.Add(offset);
                offset += word.Text.Length + 1;
            }

            if (_paragraphs.Count > 0)
            {
                ScriptText.Inlines.Add(new LineBreak());
            }

            var run = new Run(string.Join(' ', paragraph.Select(w => w.word.Text)));
            _paragraphs.Add((run, paragraph.First().index));
            ScriptText.Inlines.Add(run);
        }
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
            _ => string.Format(CultureInfo.InvariantCulture, Strings.PrompterLeft, Clock(reading.Left)),
        };
        var isMoving = reading.Step is ReadingStep.Reading or ReadingStep.CountingDown;
        ToggleButton.Content = isMoving ? "\uE769" : "\uE768";
        var action = isMoving ? Strings.PrompterPause : Strings.PrompterPlay;
        ToggleButton.ToolTip = action;
        System.Windows.Automation.AutomationProperties.SetName(ToggleButton, action);
        Bar.Width = Math.Max(Screen.ActualWidth * reading.Progress, 0);
        if (reading.Word != _shownWord && reading.Word >= 0 && Screen.ActualWidth > 0)
        {
            ShowWord(reading.Word);
        }
    }

    private void ShowWord(int word)
    {
        var (run, _) = _paragraphs[_reading!.Script.Words[word].Paragraph];
        if (run.ContentStart.GetPositionAtOffset(_offsets[word])?.GetCharacterRect(LogicalDirection.Forward) is not { IsEmpty: false } place)
        {
            return;
        }

        _shownWord = word;
        MarkText.Text = _reading.Script.Words[word].Text;
        Canvas.SetLeft(Mark, place.X - MarkPadding);
        var line = _settings.TextSize * LineRatio;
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

        var isFirst = _shownTop < 0;
        _shownTop = top;
        var time = isFirst || !SystemParameters.ClientAreaAnimation ? TimeSpan.Zero : ScrollTime;
        Scroll.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(-top, time) { EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseInOut } });
    }

    private void OnTextPressed(object sender, MouseButtonEventArgs e)
    {
        e.Handled = true;
        if (ScriptText.GetPositionFromPoint(e.GetPosition(ScriptText), snapToText: true) is not { } pressed
            || _paragraphs.FindIndex(p => p.Run == pressed.Parent) is not (>= 0 and var index))
        {
            return;
        }

        var (run, first) = _paragraphs[index];
        var end = index + 1 < _paragraphs.Count ? _paragraphs[index + 1].FirstWord : _offsets.Count;
        var offset = run.ContentStart.GetOffsetToPosition(pressed);
        GoTo(first + _offsets.GetRange(first, end - first).FindLastIndex(o => o <= offset));
    }
}
