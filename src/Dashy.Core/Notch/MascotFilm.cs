namespace Dashy.Core.Notch;

/// <summary>A short animation of the mascot, kept as one image with its frames side by side.</summary>
/// <param name="FrameWidth">In pixels, like the height.</param>
/// <param name="Left">Where a frame goes over the image of a face, with the side of that image as the unit.</param>
/// <param name="GoesBack">Plays to the end and back to the start, for films that do not end as they begin.</param>
public sealed record MascotFilm(
    string Name, int Columns, int Rows, int FrameWidth, int FrameHeight, TimeSpan FrameTime, double Left, double Top, double Width, bool GoesBack)
{
    /// <summary>Spins into a splash, from which any face can come out. The only one that does not repeat.</summary>
    public static readonly MascotFilm Transition = new("Transition", 4, 6, 400, 225, TimeSpan.FromMilliseconds(42), -0.637, -0.207, 2.275, GoesBack: false);

    private static readonly Dictionary<MascotMood, MascotFilm> Loops = new()
    {
        [MascotMood.Neutral] = Loop("IdleLoop", 8, goesBack: true),
        [MascotMood.Music] = Loop("MusicLoop", 8, goesBack: true),
        [MascotMood.Focused] = Loop("FocusLoop", 7, goesBack: true) with { Top = -0.237 }, // It stands on its feet.
        [MascotMood.Angry] = Loop("AngryLoop", 8, goesBack: false),
        [MascotMood.Thinking] = Loop("ThinkingLoop", 8, goesBack: true),
        [MascotMood.Alert] = Loop("AlertLoop", 8, goesBack: true),
        [MascotMood.Sleeping] = Loop("SleepingLoop", 8, goesBack: true),
        [MascotMood.Listening] = Loop("ListeningLoop", 8, goesBack: true),
        [MascotMood.Confused] = Loop("ConfusedLoop", 8, goesBack: true),
        [MascotMood.Ready] = Loop("ReadyLoop", 8, goesBack: true),
        [MascotMood.Urgent] = Loop("UrgentLoop", 8, goesBack: true),
        [MascotMood.Exhausted] = Loop("ExhaustedLoop", 8, goesBack: true),
        [MascotMood.Updating] = Loop("UpdatingLoop", 8, goesBack: true),
        [MascotMood.Calendar] = Loop("CalendarLoop", 8, goesBack: true),
        [MascotMood.FocusedWithMusic] = Loop("FocusMusicLoop", 8, goesBack: true),
    };

    /// <summary>The moods without a film of their own borrow the closest one.</summary>
    private static readonly Dictionary<MascotMood, MascotMood> Borrowed = new()
    {
        [MascotMood.Celebrating] = MascotMood.Ready,
        [MascotMood.Action] = MascotMood.Ready,
        [MascotMood.Timer] = MascotMood.Focused,
        [MascotMood.Searching] = MascotMood.Focused,
    };

    public static IReadOnlyCollection<MascotFilm> All { get; } = [Transition, .. Loops.Values];

    public int Count => Columns * Rows;

    public double Height => Width * FrameHeight / FrameWidth;

    /// <summary>The frames in the order in which they are shown.</summary>
    public IReadOnlyList<int> Order =>
        [.. Enumerable.Range(0, Count), .. GoesBack ? Enumerable.Range(1, Count - 2).Reverse() : []];

    public static MascotFilm Of(MascotMood mood) => Loops[Borrowed.GetValueOrDefault(mood, mood)];

    /// <summary>Position of a frame in the image, in pixels.</summary>
    public (int X, int Y) PlaceOf(int frame) => (frame % Columns * FrameWidth, frame / Columns * FrameHeight);

    private static MascotFilm Loop(string name, int columns, bool goesBack) =>
        new(name, columns, 6, 192, 192, TimeSpan.FromSeconds(1.0 / 12), -0.123, -0.152, 1.248, goesBack);
}
