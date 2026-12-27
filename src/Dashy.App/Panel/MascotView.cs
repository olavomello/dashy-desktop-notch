using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Dashy.Core.Notch;

namespace Dashy.App.Panel;

/// <summary>The mascot. It breathes slowly while visible and turns around to change its face.</summary>
internal sealed class MascotView : Image
{
    private const string Version = "01";
    private const int FramesPerSecond = 20;

    private static readonly TimeSpan HalfTurn = TimeSpan.FromMilliseconds(120);
    private static readonly TimeSpan Settle = TimeSpan.FromMilliseconds(380);

    private readonly Dictionary<MascotMood, BitmapSource> _faces = [];
    private readonly ScaleTransform _turn = new();
    private readonly ScaleTransform _breath = new();
    private readonly DispatcherTimer _reaction = new() { Interval = TimeSpan.FromSeconds(3) };
    private MascotMood _lasting;
    private MascotMood? _moment;
    private MascotMood _shown;

    public MascotView()
    {
        RenderTransform = new TransformGroup { Children = { _breath, _turn } };
        RenderTransformOrigin = new Point(0.5, 0.92); // Where it touches the ground.
        RenderOptions.SetBitmapScalingMode(this, BitmapScalingMode.HighQuality);
        Source = FaceOf(_shown);
        _reaction.Tick += (_, _) => EndReaction();
        IsVisibleChanged += (_, _) => Breathe(IsVisible && SystemParameters.ClientAreaAnimation);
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

    internal static Uri AddressOf(MascotMood mood) => new($"pack://application:,,,/Dashy;component/Assets/Mascot/{Version}/{mood}.png");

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
        if (!IsVisible || !SystemParameters.ClientAreaAnimation)
        {
            Source = FaceOf(mood);
            return;
        }

        var away = new DoubleAnimation(0, HalfTurn) { EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseIn } };
        away.Completed += (_, _) => TurnBack();
        _turn.BeginAnimation(ScaleTransform.ScaleXProperty, away);
    }

    private void TurnBack()
    {
        // The mood may have changed again during the turn.
        Source = FaceOf(_shown);
        _turn.BeginAnimation(ScaleTransform.ScaleXProperty, new DoubleAnimation(1, Settle)
        {
            EasingFunction = new ElasticEase { Oscillations = 1, Springiness = 5 },
        });
    }

    private void Breathe(bool isBreathing)
    {
        var breath = new DoubleAnimation(1, 1.035, TimeSpan.FromSeconds(1.6))
        {
            AutoReverse = true,
            RepeatBehavior = RepeatBehavior.Forever,
            EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut },
        };
        Timeline.SetDesiredFrameRate(breath, FramesPerSecond);
        _breath.BeginAnimation(ScaleTransform.ScaleYProperty, isBreathing ? breath : null);
    }

    private BitmapSource FaceOf(MascotMood mood)
    {
        if (!_faces.TryGetValue(mood, out var face))
        {
            face = new BitmapImage(AddressOf(mood));
            face.Freeze();
            _faces.Add(mood, face);
        }

        return face;
    }
}
