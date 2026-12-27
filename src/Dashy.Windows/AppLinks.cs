using Windows.System;

namespace Dashy.Windows;

/// <summary>Links that open an installed app instead of a web page.</summary>
public static class AppLinks
{
    /// <summary>True when an installed app opens this kind of link. A leftover entry in the registry does not count.</summary>
    public static async Task<bool> HasAppAsync(Uri link) =>
        await Launcher.QueryUriSupportAsync(link, LaunchQuerySupportType.Uri) == LaunchQuerySupportStatus.Available;
}
