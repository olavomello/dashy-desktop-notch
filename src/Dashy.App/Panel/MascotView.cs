using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Dashy.Core.Notch;

namespace Dashy.App.Panel;

/// <summary>The mascot. It always moves while visible, plays with the pointer and turns into a splash to change its face.</summary>
internal sealed class MascotView : Grid
{
    private const string Folder = "pack://application:,,,/Dashy;component/Assets/Mascot/01/";

    private readonly MascotLife _life;
    private readonly Dictionary<MascotFilm, ObjectAnimationUsingKeyFrames> _films = [];
    private readonly ScaleTransform _bounce = new();
    private readonly Image _screen = new() { Stretch = Stretch.Fill };
    private readonly DispatcherTimer _next = new();
    private MascotMood _shown;
    private MascotFilm _playing = MascotFilm.Of(MascotMood.Neutral);

    public MascotView()
        : this(new MascotLife(TimeProvider.System, Random.Shared))
    {
    }

    internal MascotView(MascotLife life)
    {
        _life = life;
        _screen.RenderTransform = _bounce;
        _screen.RenderTransformOrigin = new Point(0.5, 0.76); // Where it touches the ground.
        RenderOptions.SetBitmapScalingMode(this, BitmapScalingMode.HighQuality);
        Background = Brushes.Transparent; // The pointer stays on it between its films.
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
        if (IsVisible)
        {
            _life.Appear();
        }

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
        if (_playing == MascotFilm.Transition || _playing == MascotFilm.Of(mood))
        {
            return; // The splash ends in it, or it looks the same.
        }

        // Loads both now, so that the splash ends smoothly.
        AnimationOf(MascotFilm.Transition);
        AnimationOf(MascotFilm.Of(mood));
        Play(IsMoving ? MascotFilm.Transition : MascotFilm.Of(mood));
    }

    /// <summary>Shows the current face, which may have changed again during the splash.</summary>
    private void ShowFace() => Play(MascotFilm.Of(_shown));

    private void Play(MascotFilm film)
    {
        _playing = film;
        PlaceScreen();
        var animation = AnimationOf(film);
        _screen.Source = (ImageSource)animation.KeyFrames[0].Value; // The animation itself only starts with the next frame of the screen.
        _screen.BeginAnimation(Image.SourceProperty, IsMoving ? animation : null);
    }

    private void PlaceScreen()
    {
        Canvas.SetLeft(_screen, _playing.Left * ActualWidth);
        Canvas.SetTop(_screen, _playing.Top * ActualWidth);
        _screen.Width = _playing.Width * ActualWidth;
        _screen.Height = _playing.Height * ActualWidth;
    }

    /// <summary>A square as high as there is room for.</summary>
    protected override Size MeasureOverride(Size constraint)
    {
        base.MeasureOverride(constraint);
        var side = Math.Min(constraint.Width, constraint.Height);
        return double.IsInfinity(side) ? default : new Size(side, side);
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

    private object LastFrameOf(MascotFilm film) => AnimationOf(film).KeyFrames[film.Count - 1].Value;

    private ObjectAnimationUsingKeyFrames AnimationOf(MascotFilm film)
    {
        if (_films.TryGetValue(film, out var animation))
        {
            return animation;
        }

        // A sheet takes some megabytes of memory, so only the ones in use stay.
        foreach (var old in _films.Keys.Where(f => f != MascotFilm.Transition && f != _playing).ToList())
        {
            _films.Remove(old);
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

    private static BitmapImage Load(string name)
    {
        var image = new BitmapImage();
        image.BeginInit();
        image.CacheOption = BitmapCacheOption.OnLoad;
        image.UriSource = AddressOf(name);
        image.EndInit();
        image.Freeze();
        return image;
    }
}
