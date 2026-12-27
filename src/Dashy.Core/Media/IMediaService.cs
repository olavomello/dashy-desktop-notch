namespace Dashy.Core.Media;

public enum MediaCommand
{
    Toggle,
    Next,
    Previous,
}

public interface IMediaService : IDisposable
{
    /// <summary>Null when nothing can be controlled.</summary>
    MediaSnapshot? Current { get; }

    /// <summary>Set when the system does not offer media information at all.</summary>
    Exception? Failure { get; }

    /// <summary>May arrive on any thread.</summary>
    event EventHandler? Changed;

    /// <summary>Asks the player to act. A player that refuses or is gone is ignored.</summary>
    Task SendAsync(MediaCommand command);
}
