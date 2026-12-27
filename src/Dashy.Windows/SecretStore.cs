using System.Security.Cryptography;
using System.Text;
using Dashy.Core.Platform;

namespace Dashy.Windows;

/// <summary>Keeps a secret in a file encrypted by Windows for the current user.</summary>
/// <param name="path">Full path of the file.</param>
/// <param name="purpose">Mixed into the encryption, so one secret cannot be used in the place of another.</param>
public sealed class SecretStore(string path, string purpose) : ISecretStore
{
    private readonly byte[] _entropy = Encoding.UTF8.GetBytes(purpose);

    public string? Load()
    {
        try
        {
            return Encoding.UTF8.GetString(ProtectedData.Unprotect(File.ReadAllBytes(path), _entropy, DataProtectionScope.CurrentUser));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or CryptographicException)
        {
            return null;
        }
    }

    public void Save(string? secret)
    {
        if (secret is null)
        {
            File.Delete(path);
            return;
        }

        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        var temporary = path + ".tmp";
        try
        {
            File.WriteAllBytes(temporary, ProtectedData.Protect(Encoding.UTF8.GetBytes(secret), _entropy, DataProtectionScope.CurrentUser));
            File.Move(temporary, path, overwrite: true);
        }
        finally
        {
            File.Delete(temporary);
        }
    }
}
