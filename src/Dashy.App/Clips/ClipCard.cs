using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Dashy.App.Shell;
using Dashy.Core.Clips;

namespace Dashy.App.Clips;

/// <summary>One clip as shown in the notch. It stays the same while the clip exists, so its picture loads once.</summary>
internal sealed class ClipCard : INotifyPropertyChanged
{
    public const double Height = 124;
    private const double Narrow = 84;
    private const double Medium = 100;
    private const double Wide = 144;
    private const double Widest = 176;
    private const int ShortText = 28;

    private readonly DispatcherTimer _notice = new() { Interval = TimeSpan.FromSeconds(1.2) };

    public ClipCard(Clip clip)
    {
        Clip = clip;
        Title = ClipText.TitleOf(clip);
        Detail = ClipText.DetailOf(clip);
        Width = clip.Kind switch
        {
            ClipKind.Color => Narrow,
            ClipKind.Files => Medium,
            ClipKind.Text when Title.Length <= ShortText => Medium,
            _ => Wide,
        };
        if (ClipColor.TryParse(clip.Text, out var color))
        {
            Swatch = new SolidColorBrush(Color.FromRgb(color.Red, color.Green, color.Blue));
            Swatch.Freeze();
            Ink = color.IsLight ? Brushes.Black : Brushes.White;
        }

        _notice.Tick += (_, _) => Notify(null);
        LoadPicture();
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public Clip Clip { get; private set; }

    public ClipKind Kind => Clip.Kind;

    public string Title { get; }

    /// <summary>A short text can be read from afar.</summary>
    public double TitleSize => Title.Length <= ShortText ? 15 : 12.5;

    public string Detail { get; private set; }

    public string Age { get; private set; } = "";

    public Brush? Swatch { get; }

    /// <summary>Color of the words over the swatch.</summary>
    public Brush Ink { get; } = Brushes.White;

    /// <summary>The image itself, or the icon of the file.</summary>
    public ImageSource? Picture { get; private set; }

    public double Width { get; private set; }

    public bool CanPin => PinnedClips.CanPin(Kind);

    public bool IsPinned => Clip.IsPinned;

    public string PinName => IsPinned ? Strings.ClipUnpin : Strings.ClipPin;

    /// <summary>True for the one a paste would give now.</summary>
    public bool IsCurrent { get; private set; }

    /// <summary>What just happened, shown over the card for a moment.</summary>
    public string? Notice { get; private set; }

    public string AccessibleName => $"{Strings.ClipCopy}: {Title}";

    public void Update(Clip clip, bool isCurrent, DateTimeOffset now)
    {
        (Clip, IsCurrent, Age) = (clip, isCurrent, ClipText.AgeOf(clip.CopiedAt, now));
        Raise("");
    }

    public void Notify(string? notice)
    {
        _notice.Stop();
        Notice = notice;
        if (notice is not null)
        {
            _notice.Start();
        }

        Raise(nameof(Notice));
    }

    private async void LoadPicture()
    {
        if (Kind == ClipKind.Files)
        {
            var path = Clip.Paths[0];
            Picture = await Task.Run(() => FileIcon.Of(path));
        }
        else if (Kind == ClipKind.Image && await Task.Run(() => TryRead(Clip)) is var (picture, width, height))
        {
            Picture = picture;
            Detail = string.Create(CultureInfo.InvariantCulture, $"{width} × {height}");
            Width = Math.Clamp(Height * width / height, Narrow, Widest);
        }

        Raise("");
    }

    private static (BitmapSource Picture, int Width, int Height)? TryRead(Clip clip)
    {
        try
        {
            var (width, height) = ClipImage.SizeOf(clip.Image);
            return (ClipImage.Thumbnail(clip.Image), width, height);
        }
        catch (Exception e) when (e is NotSupportedException or IOException or ExternalException or ArgumentException)
        {
            return null; // A damaged picture still can be copied, as it came.
        }
    }

    /// <param name="property">Empty for all of them.</param>
    private void Raise([CallerMemberName] string property = "") => PropertyChanged?.Invoke(this, new(property));
}
