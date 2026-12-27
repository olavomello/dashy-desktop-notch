using System.Collections.Immutable;
using System.Text.Json;
using Dashy.Core.Platform;

namespace Dashy.Core.Clips;

/// <summary>Keeps the pinned texts between sessions, readable only by the current Windows user.</summary>
public sealed class PinnedClips(ISecretStore store)
{
    private ImmutableList<Clip>? _saved;

    /// <summary>Images are not kept, because of their size.</summary>
    public static bool CanPin(ClipKind kind) => kind != ClipKind.Image;

    public IReadOnlyList<Clip> Load()
    {
        try
        {
            var entries = store.Load() is { } text ? JsonSerializer.Deserialize<List<Entry?>>(text) : null;
            _saved = [.. (entries ?? []).OfType<Entry>().Where(IsUsable).Select(ToClip)];
        }
        catch (JsonException)
        {
            _saved = [];
        }

        return _saved;
    }

    /// <summary>Saves the pinned ones, unless they are the same as before.</summary>
    /// <exception cref="IOException">The file could not be written.</exception>
    /// <exception cref="UnauthorizedAccessException">The file or folder is not writable.</exception>
    public void Save(IEnumerable<Clip> clips)
    {
        ImmutableList<Clip> pinned = [.. clips.Where(c => c.IsPinned && CanPin(c.Kind))];
        if (_saved is not null && _saved.SequenceEqual(pinned))
        {
            return;
        }

        store.Save(pinned.IsEmpty ? null : JsonSerializer.Serialize(pinned.Select(c => new Entry(c.Kind, c.Text, c.CopiedAt))));
        _saved = pinned;
    }

    private static bool IsUsable(Entry entry) => Enum.IsDefined(entry.Kind) && CanPin(entry.Kind) && !string.IsNullOrEmpty(entry.Text);

    private static Clip ToClip(Entry entry) => new(Guid.NewGuid(), entry.Kind, entry.Text, entry.CopiedAt) { IsPinned = true };

    private sealed record Entry(ClipKind Kind, string Text, DateTimeOffset CopiedAt);
}
