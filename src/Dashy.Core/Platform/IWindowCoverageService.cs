namespace Dashy.Core.Platform;

public interface IWindowCoverageService
{
    /// <summary>Returns <see cref="WindowCoverage.None"/> for a monitor that no longer exists.</summary>
    WindowCoverage GetCoverage(string monitorId);

    /// <summary>Raised when the coverage of any monitor may have changed. May arrive on any thread.</summary>
    event EventHandler? Changed;
}
