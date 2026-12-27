namespace Dashy.App.Spotify;

/// <summary>
/// Decides when the closed Spotify window gives its memory back, which is a lot. A pause is not the end, so a song
/// that was playing can be resumed from the notch for a while.
/// </summary>
internal sealed class IdleRule
{
    public static readonly TimeSpan Patience = TimeSpan.FromMinutes(10);

    /// <summary>Without any song yet. Not zero, because the sound is noticed a moment after it starts.</summary>
    public static readonly TimeSpan ShortPatience = TimeSpan.FromMinutes(1);

    private bool _hasPlayed;
    private DateTimeOffset _silentSince;

    /// <param name="isInUse">The window is on the screen.</param>
    public bool IsOver(bool isInUse, bool isPlaying, DateTimeOffset now)
    {
        _hasPlayed |= isPlaying;
        if (isInUse || isPlaying)
        {
            _silentSince = now;
            return false;
        }

        return now - _silentSince >= (_hasPlayed ? Patience : ShortPatience);
    }
}
