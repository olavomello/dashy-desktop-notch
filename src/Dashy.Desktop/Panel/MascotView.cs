using Avalonia;
using Avalonia.Animation;
using Avalonia.Animation.Easings;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Styling;
using Avalonia.Threading;
using Dashy.Core.Notch;

namespace Dashy.Desktop.Panel;

/// <summary>The mascot. It breathes slowly while visible and turns around to change its face.</summary>
internal sealed class MascotView : Image
{
    private static readonly TimeSpan HalfTurn = TimeSpan.FromMilliseconds(140);

    private readonly Dictionary<MascotMood, Bitmap> _faces = [];
    private readonly ScaleTransform _turn = new()
    {
        Transitions = [new DoubleTransition { Property = ScaleTransform.ScaleXProperty, Duration = HalfTurn, Easing = new SineEaseInOut() }],
    };

    private readonly DispatcherTimer _halfway = new() { Interval = HalfTurn };
    private readonly DispatcherTimer _reaction = new() { Interval = TimeSpan.FromSeconds(3) };
    private MascotMood _lasting;
    private MascotMood? _moment;
    private MascotMood _shown;
    private CancellationTokenSource? _breath;

    public MascotView()
    {
        RenderTransform = _turn;
        RenderTransformOrigin = new RelativePoint(0.5, 0.92, RelativeUnit.Relative); // Where it touches the ground.
        RenderOptions.SetBitmapInterpolationMode(this, BitmapInterpolationMode.HighQuality);
        Source = FaceOf(_shown);
        _halfway.Tick += (_, _) => TurnBack();
        _reaction.Tick += (_, _) => EndReaction();
    }

    /// <summary>Sets the face for as long as things stay as they are.</summary>
    public void Show(MascotMood mood)
    {
        _lasting = mood;
        Update();
    }

    /// <summary>Shows a face for a moment, and then goes back.</summary>
    public void React(MascotMood mood)
    {
        _moment = mood;
        _reaction.Stop();
        _reaction.Start();
        Update();
    }

    /// <summary>Only moves while someone can see it.</summary>
    public void SetBreathing(bool isBreathing)
    {
        _breath?.Cancel();
        _breath?.Dispose();
        _breath = isBreathing ? new CancellationTokenSource() : null;
        if (_breath is { } breath)
        {
            _ = Breath().RunAsync(this, breath.Token);
        }
    }

    private static Animation Breath() => new()
    {
        Duration = TimeSpan.FromSeconds(1.6),
        IterationCount = IterationCount.Infinite,
        PlaybackDirection = PlaybackDirection.Alternate,
        Easing = new SineEaseInOut(),
        Children =
        {
            new KeyFrame { Cue = new Cue(0), Setters = { new Setter(ScaleTransform.ScaleYProperty, 1.0) } },
            new KeyFrame { Cue = new Cue(1), Setters = { new Setter(ScaleTransform.ScaleYProperty, 1.035) } },
        },
    };

    private void EndReaction()
    {
        _reaction.Stop();
        _moment = null;
        Update();
    }

    private void Update()
    {
        var mood = _moment ?? _lasting;
        if (mood == _shown)
        {
            return;
        }

        _shown = mood;
        _turn.ScaleX = 0;
        _halfway.Start();
    }

    private void TurnBack()
    {
        // The mood may have changed again during the turn.
        _halfway.Stop();
        Source = FaceOf(_shown);
        _turn.ScaleX = 1;
    }

    private Bitmap FaceOf(MascotMood mood)
    {
        if (!_faces.TryGetValue(mood, out var face))
        {
            using var file = AssetLoader.Open(new Uri($"avares://Dashy.Desktop/Assets/Mascot/{mood}.png"));
            _faces[mood] = face = new Bitmap(file);
        }

        return face;
    }
}
