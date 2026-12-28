using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Threading;
using Dashy.Core.Notch;

namespace Dashy.Desktop.Panel;

/// <summary>The mascot. It always moves while visible, plays with the pointer and turns into a splash to change its face.</summary>
internal sealed class MascotView : Avalonia.Controls.Panel
{
    private readonly MascotLife _life;
    private readonly Dictionary<MascotFilm, CroppedBitmap[]> _films = [];
    private readonly Image _screen = new() { Stretch = Stretch.Fill };
    private readonly DispatcherTimer _next = new();
    private readonly DispatcherTimer _frame = new(DispatcherPriority.Render);
    private MascotMood _shown;
    private MascotFilm _playing = MascotFilm.Of(MascotMood.Neutral);
    private int _position;
    private bool _isAwake;

    public MascotView()
        : this(new MascotLife(TimeProvider.System, Random.Shared))
    {
    }

    internal MascotView(MascotLife life)
    {
        _life = life;
        RenderOptions.SetBitmapInterpolationMode(this, BitmapInterpolationMode.HighQuality);
        Background = Brushes.Transparent; // The pointer stays on it between its films.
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
        if (isAwake)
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
            if (_playing != MascotFilm.Transition && _playing != MascotFilm.Of(mood))
            {
                // Loads both now, so that the splash ends smoothly.
                FramesOf(MascotFilm.Transition);
                FramesOf(MascotFilm.Of(mood));
                Play(MascotFilm.Transition);
            }
        }
    }

    /// <summary>Shows the current face, which may have changed again during the splash.</summary>
    private void ShowFace() => Play(MascotFilm.Of(_shown));

    private void Play(MascotFilm film)
    {
        (_playing, _position) = (film, 0);
        _screen.Source = FramesOf(film)[0];
        PlaceScreen();
        _frame.Interval = film.FrameTime;
        _frame.IsEnabled = _isAwake;
    }

    private void Advance()
    {
        _position++;
        var frames = FramesOf(_playing);
        if (_playing == MascotFilm.Transition && _position == frames.Length)
        {
            ShowFace();
            return;
        }

        _screen.Source = frames[_position % frames.Length];
    }

    private void PlaceScreen()
    {
        var side = Bounds.Width;
        Canvas.SetLeft(_screen, _playing.Left * side);
        Canvas.SetTop(_screen, _playing.Top * side);
        (_screen.Width, _screen.Height) = (_playing.Width * side, _playing.Height * side);
    }

    /// <summary>A square as high as there is room for.</summary>
    protected override Size MeasureOverride(Size availableSize)
    {
        base.MeasureOverride(availableSize);
        var side = Math.Min(availableSize.Width, availableSize.Height);
        return double.IsInfinity(side) ? default : new Size(side, side);
    }

    private CroppedBitmap[] FramesOf(MascotFilm film)
    {
        if (!_films.TryGetValue(film, out var frames))
        {
            // A sheet takes some megabytes of memory, so only the ones in use stay.
            foreach (var old in _films.Keys.Where(f => f != MascotFilm.Transition && f != _playing).ToList())
            {
                _films.Remove(old);
            }

            var sheet = Load(film.Name);
            frames = [.. film.Order.Select(film.PlaceOf)
                .Select(p => new CroppedBitmap(sheet, new PixelRect(p.X, p.Y, film.FrameWidth, film.FrameHeight)))];
            _films.Add(film, frames);
        }

        return frames;
    }

    private static Bitmap Load(string name)
    {
        using var file = AssetLoader.Open(new Uri($"avares://Dashy.Desktop/Assets/Mascot/{name}.png"));
        return new Bitmap(file);
    }
}
