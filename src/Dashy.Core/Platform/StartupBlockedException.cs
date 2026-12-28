namespace Dashy.Core.Platform;

/// <summary>Only the user can turn it on again, in the settings of Windows.</summary>
public sealed class StartupBlockedException() : InvalidOperationException("The start with Windows is blocked.");
