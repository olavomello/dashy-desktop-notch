using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Dashy.Core.Notch;

namespace Dashy.App.Panel;

/// <summary>The mascot. It breathes slowly while visible, plays with the pointer and turns into a splash to change its face.</summary>
internal sealed class MascotView : Grid
{
    private const string Folder = "pack://application:,,,/Dashy;component/Assets/Mascot/01/";
    private const int FramesPerSecond = 20;

    private readonly MascotLife _life;
    private readonly Dictionary<MascotMood, BitmapSource> _faces = [];
    private readonly Dictionary<MascotFilm, ObjectAnimationUsingKeyFrames> _films = [];
    private readonly ScaleTransform _bounce = new();
    private readonly ScaleTransform _breath = new();
    private readonly Image _face;
    private readonly Image _screen = new() { Stretch = Stretch.Fill };
    private readonly DispatcherTimer _next = new();
    private MascotMood _shown;
    private MascotFilm? _playing;

    public MascotView()
        : this(new MascotLife(TimeProvider.System, Random.Shared))
    {
    }

    internal MascotView(MascotLife life)
    {
        _life = life;
        _face = new Image
        {
            RenderTransform = new TransformGroup { Children = { _breath, _bounce } },
            RenderTransformOrigin = new Point(0.5, 0.8), // Where it touches the ground.
            Source = FaceOf(_shown),
        };
        RenderOptions.SetBitmapScalingMode(this, BitmapScalingMode.HighQuality);
        Background = Brushes.Transparent; // The pointer stays on it while the face is away.
        Children.Add(_face);
        Children.Add(new Canvas { Children = { _screen }, IsHitTestVisible = false }); // Splashes go beyond the face.
        _next.Tick += (_, _) => Update();
        SizeChanged += (_, _) => PlaceScreen();
        IsVisibleChanged += (_, _) => OnVisibleChanged();
        MouseEnter += (_, _) =>
        {
            _life.Touch();
            Update();
        };
    }

    private bool IsMoving => IsVisible && SystemParameters.ClientAreaAnimation;

    /// <summary>Sets the face for as long as things stay as they are.</summary>
    public void Show(MascotMood mood)
    {
        _life.Show(mood);
        Update();
    }

    /// <summary>Shows a face for a moment, and then goes back.</summary>
    public void React(MascotMood mood)
    {
        _life.React(mood);
        Update();
    }

    /// <summary>The user did something in the notch.</summary>
    public void Wake()
    {
        _life.Act();
        Update();
    }

    internal static Uri AddressOf(string name) => new($"{Folder}{name}.png");

    private void OnVisibleChanged()
    {
        Breathe(IsMoving);
        _shown = _life.Look();
        ShowFace();
        Update();
    }

    private void Update()
    {
        _next.Stop();
        if (!IsVisible)
        {
            return; // It looks again when it is back.
        }

        var mood = _life.Look();
        if (_life.NextChange is { } wait)
        {
            _next.Interval = wait + TimeSpan.FromMilliseconds(20);
            _next.Start();
        }

        if (mood == _shown)
        {
            return;
        }

        _shown = mood;
        if (!IsMoving)
        {
            ShowFace();
        }
        else if (_playing != MascotFilm.Transition)
        {
            Play(MascotFilm.Transition);
        }
    }

    /// <summary>Shows the current face, which may have changed again during the splash.</summary>
    private void ShowFace()
    {
        _face.Source = FaceOf(_shown);
        Play(IsMoving ? MascotFilm.Of(_shown) : null);
    }

    private void Play(MascotFilm? film)
    {
        _playing = film;
        _face.Opacity = film is null ? 1 : 0;
        PlaceScreen();
        var animation = film is null ? null : AnimationOf(film);
        _screen.Source = (ImageSource?)animation?.KeyFrames[0].Value; // The animation itself only starts with the next frame of the screen.
        _screen.BeginAnimation(Image.SourceProperty, animation);
    }

    private void PlaceScreen()
    {
        if (_playing is { } film)
        {
            Canvas.SetLeft(_screen, film.Left * ActualWidth);
            Canvas.SetTop(_screen, film.Top * ActualWidth);
            _screen.Width = film.Width * ActualWidth;
            _screen.Height = film.Height * ActualWidth;
        }
    }

    private void EndTransition()
    {
        // The end of one that was interrupted says nothing.
        if (_playing != MascotFilm.Transition || _screen.Source != LastFrameOf(MascotFilm.Transition))
        {
            return;
        }

        ShowFace();
        var settle = new DoubleAnimation(0.88, 1, TimeSpan.FromMilliseconds(380)) { EasingFunction = new ElasticEase { Oscillations = 1, Springiness = 5 } };
        _bounce.BeginAnimation(ScaleTransform.ScaleYProperty, settle);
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

    private object LastFrameOf(MascotFilm film) => AnimationOf(film).KeyFrames[film.Count - 1].Value;

    private ObjectAnimationUsingKeyFrames AnimationOf(MascotFilm film)
    {
        if (_films.TryGetValue(film, out var animation))
        {
            return animation;
        }

        var sheet = Load(film.Name);
        var order = film.Order;
        animation = new ObjectAnimationUsingKeyFrames
        {
            Duration = film.FrameTime * order.Count,
            RepeatBehavior = film == MascotFilm.Transition ? new RepeatBehavior(1) : RepeatBehavior.Forever,
        };
        for (var i = 0; i < order.Count; i++)
        {
            var (x, y) = film.PlaceOf(order[i]);
            var frame = new CroppedBitmap(sheet, new Int32Rect(x, y, film.FrameWidth, film.FrameHeight));
            frame.Freeze();
            animation.KeyFrames.Add(new DiscreteObjectKeyFrame(frame, film.FrameTime * i));
        }

        if (film == MascotFilm.Transition)
        {
            animation.Completed += (_, _) => EndTransition();
        }

        animation.Freeze();
        _films.Add(film, animation);
        return animation;
    }

    private BitmapSource FaceOf(MascotMood mood)
    {
        if (!_faces.TryGetValue(mood, out var face))
        {
            _faces.Add(mood, face = Load(mood.ToString()));
        }

        return face;
    }

    private static BitmapImage Load(string name)
    {
        var image = new BitmapImage(AddressOf(name));
        image.Freeze();
        return image;
    }
}
