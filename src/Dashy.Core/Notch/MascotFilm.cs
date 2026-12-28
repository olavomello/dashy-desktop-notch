namespace Dashy.Core.Notch;

/// <summary>A short animation of the mascot, kept as one image with its frames side by side.</summary>
/// <param name="FrameWidth">In pixels, like the height.</param>
/// <param name="Left">Where a frame goes over the image of a face, with the side of that image as the unit.</param>
public sealed record MascotFilm(
    string Name, int Columns, int Rows, int FrameWidth, int FrameHeight, TimeSpan FrameTime, double Left, double Top, double Width)
{
    /// <summary>Spins into a splash, from which any face can come out.</summary>
    public static readonly MascotFilm Transition = new("Transition", 4, 6, 400, 225, TimeSpan.FromMilliseconds(42), -0.637, -0.207, 2.275);

    /// <summary>Starts and ends with the same picture, to be repeated.</summary>
    public static readonly MascotFilm Angry = new("AngryLoop", 8, 6, 192, 192, TimeSpan.FromSeconds(1.0 / 12), -0.123, -0.152, 1.248);

    public int Count => Columns * Rows;

    public double Height => Width * FrameHeight / FrameWidth;

    /// <summary>Position of a frame in the image, in pixels.</summary>
    public (int X, int Y) PlaceOf(int frame) => (frame % Columns * FrameWidth, frame / Columns * FrameHeight);
}
