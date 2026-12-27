namespace Dashy.Core.Platform;

/// <param name="Id">Stable identifier, used to remember the user's choice.</param>
/// <param name="Name">Name shown to the user.</param>
/// <param name="Scale">Display scaling, where 1.0 means 100%.</param>
public sealed record MonitorInfo(
    string Id,
    string Name,
    bool IsPrimary,
    ScreenRect Bounds,
    ScreenRect WorkArea,
    double Scale);
