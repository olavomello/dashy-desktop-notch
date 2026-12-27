namespace Dashy.Core.Media;

/// <summary>What is playing, as reported at <see cref="MeasuredAt"/>.</summary>
public sealed record MediaSnapshot
{
    /// <summary>What Windows calls the player.</summary>
    public string Source { get; init; } = "";

    public string Title { get; init; } = "";

    public string Artist { get; init; } = "";

    /// <summary>Encoded image, or null when the player offers none. It comes from other apps, so decode it with care.</summary>
    public byte[]? Cover { get; init; }

    public bool IsPlaying { get; init; }

    public bool CanToggle { get; init; }

    public bool CanGoNext { get; init; }

    public bool CanGoPrevious { get; init; }

    /// <summary>Zero when unknown, such as in a live stream.</summary>
    public TimeSpan Duration { get; init; }

    public TimeSpan Position { get; init; }

    public DateTimeOffset MeasuredAt { get; init; }

    public double Rate { get; init; } = 1;

    /// <summary>Players report the position only now and then, so it is estimated in between.</summary>
    public TimeSpan PositionAt(DateTimeOffset now)
    {
        var elapsed = IsPlaying && now > MeasuredAt ? (now - MeasuredAt) * Rate : TimeSpan.Zero;
        var position = Position + elapsed;
        return position < TimeSpan.Zero ? TimeSpan.Zero : position > Duration ? Duration : position;
    }
}
