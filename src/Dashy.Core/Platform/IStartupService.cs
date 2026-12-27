namespace Dashy.Core.Platform;

/// <summary>Controls whether the app starts with Windows for the current user.</summary>
public interface IStartupService
{
    bool IsEnabled { get; }

    void SetEnabled(bool enabled);
}
