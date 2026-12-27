namespace Dashy.Core.Platform;

/// <summary>Keeps one secret that only the current Windows user can read.</summary>
public interface ISecretStore
{
    /// <summary>Null when there is none, or when it cannot be read on this computer or by this user.</summary>
    string? Load();

    /// <summary>Replaces the secret. Null removes it.</summary>
    /// <exception cref="IOException">The file could not be written.</exception>
    /// <exception cref="UnauthorizedAccessException">The file or folder is not writable.</exception>
    void Save(string? secret);
}
