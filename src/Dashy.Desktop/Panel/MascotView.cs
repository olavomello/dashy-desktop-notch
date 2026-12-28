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

/// <summary>The mascot. It breathes slowly while visible, plays with the pointer and turns into a splash to change its face.</summary>
internal sealed class MascotView : Avalonia.Controls.Panel
{
    private readonly MascotLife _life;
    private readonly Dictionary<MascotMood, Bitmap> _faces = [];
    private readonly Dictionary<MascotFilm, CroppedBitmap[]> _films = [];
    private readonly Image _face;
    private readonly Image _screen = new() { Stretch = Stretch.Fill };
    private readonly DispatcherTimer _next = new();
    private readonly DispatcherTimer _frame = new(DispatcherPriority.Render);
    private MascotMood _shown;
    private MascotFilm? _playing;
    private int _position;
    private bool _isAwake;
    private CancellationTokenSource? _breath;

    public MascotView()
        : this(new MascotLife(TimeProvider.System, Random.Shared))
    {
    }

    internal MascotView(MascotLife life)
    {
        _life = life;
        _face = new Image
        {
            RenderTransform = new ScaleTransform(),
            RenderTransformOrigin = new RelativePoint(0.5, 0.8, RelativeUnit.Relative), // Where it touches the ground.
            Source = FaceOf(_shown),
        };
        RenderOptions.SetBitmapInterpolationMode(this, BitmapInterpolationMode.HighQuality);
        Background = Brushes.Transparent; // The pointer stays on it while the face is away.
        Children.Add(_face);
        Children.Add(new Canvas { Children = { _screen }, IsHitTestVisible = false }); // Splashes go beyond the face.
        _next.Tick += (_, _) => Update();
        _frame.Tick += (_, _) => Advance();
        SizeChanged += (_, _) => PlaceScreen();
        PointerEntered += (_, _) =>
        {
            _life.Touch();
            Update();
        };
    }

    /// <summary>The face it has, or is about to have.</summary>
    internal MascotMood Shown => _shown;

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

    /// <summary>Only moves while someone can see it.</summary>
    public void SetAwake(bool isAwake)
    {
        _isAwake = isAwake;
        _breath?.Cancel();
        _breath?.Dispose();
        _breath = isAwake ? new CancellationTokenSource() : null;
        if (_breath is { } breath)
        {
            _ = Breath().RunAsync(_face, breath.Token);
        }

        _shown = _life.Look();
        ShowFace();
        Update();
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

    private void Update()
    {
        _next.Stop();
        if (!_isAwake)
        {
            return; // It looks again when it is back.
        }

        var mood = _life.Look();
        if (_life.NextChange is { } wait)
        {
            _next.Interval = wait + TimeSpan.FromMilliseconds(20);
            _next.Start();
        }

        if (mood != _shown)
        {
            _shown = mood;
            if (_playing != MascotFilm.Transition)
            {
                Play(MascotFilm.Transition);
            }
        }
    }

    /// <summary>Shows the current face, which may have changed again during the splash.</summary>
    private void ShowFace()
    {
        _face.Source = FaceOf(_shown);
        Play(_shown == MascotMood.Angry && _isAwake ? MascotFilm.Angry : null);
    }

    private void Play(MascotFilm? film)
    {
        _frame.Stop();
        (_playing, _position) = (film, 0);
        _face.Opacity = film is null ? 1 : 0;
        _screen.Source = film is null ? null : FramesOf(film)[0];
        PlaceScreen();
        if (film is not null)
        {
            _frame.Interval = film.FrameTime;
            _frame.Start();
        }
    }

    private void Advance()
    {
        if (_playing is not { } film)
        {
            return;
        }

        _position++;
        if (film == MascotFilm.Transition && _position == film.Count)
        {
            ShowFace();
            return;
        }

        _screen.Source = FramesOf(film)[_position % film.Count];
    }

    private void PlaceScreen()
    {
        if (_playing is { } film)
        {
            var side = Bounds.Width;
            Canvas.SetLeft(_screen, film.Left * side);
            Canvas.SetTop(_screen, film.Top * side);
            (_screen.Width, _screen.Height) = (film.Width * side, film.Height * side);
        }
    }

    private CroppedBitmap[] FramesOf(MascotFilm film)
    {
        if (!_films.TryGetValue(film, out var frames))
        {
            var sheet = Load(film.Name);
            frames = [.. Enumerable.Range(0, film.Count).Select(film.PlaceOf)
                .Select(p => new CroppedBitmap(sheet, new PixelRect(p.X, p.Y, film.FrameWidth, film.FrameHeight)))];
            _films.Add(film, frames);
        }

        return frames;
    }

    private Bitmap FaceOf(MascotMood mood)
    {
        if (!_faces.TryGetValue(mood, out var face))
        {
            _faces.Add(mood, face = Load(mood.ToString()));
        }

        return face;
    }

    private static Bitmap Load(string name)
    {
        using var file = AssetLoader.Open(new Uri($"avares://Dashy.Desktop/Assets/Mascot/{name}.png"));
        return new Bitmap(file);
    }
}
