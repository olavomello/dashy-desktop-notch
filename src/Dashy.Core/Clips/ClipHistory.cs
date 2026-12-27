using System.Collections.Immutable;

namespace Dashy.Core.Clips;

/// <summary>What was copied, newest first, with the pinned ones before the others. It lives in memory only.</summary>
public sealed class ClipHistory
{
    public const int MaxItems = 60;
    public const int MaxTextLength = 500_000;
    public const long MaxBytes = 64 * 1024 * 1024;

    public ClipHistory(IEnumerable<Clip> pinned) => Items = [.. pinned.Take(MaxItems)];

    public event EventHandler? Changed;

    public ImmutableList<Clip> Items { get; private set; }

    /// <summary>The one a paste would give now. Null when the clipboard has something that is not here.</summary>
    public Guid? CurrentId { get; private set; }

    /// <summary>Adds something just copied. When it is already here, it comes back to the front.</summary>
    public void Add(Clip clip)
    {
        var known = Items.Find(i => i.IsSameAs(clip));
        var added = known is null ? clip : known with { CopiedAt = clip.CopiedAt };
        CurrentId = added.Id;
        Set(Trim(Items.RemoveAll(i => i.Id == added.Id).Insert(0, added)));
    }

    /// <summary>Says what is on the clipboard now, without changing the order.</summary>
    public void SetCurrent(Guid? id)
    {
        if (id != CurrentId)
        {
            CurrentId = id;
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }

    public void TogglePin(Guid id)
    {
        if (Items.Find(i => i.Id == id) is { } clip)
        {
            Set(Items.Replace(clip, clip with { IsPinned = !clip.IsPinned }));
        }
    }

    public void Remove(Guid id) => Set(Items.RemoveAll(i => i.Id == id));

    /// <summary>Forgets everything that is not pinned.</summary>
    public void Clear() => Set(Items.RemoveAll(i => !i.IsPinned));

    /// <summary>Finds what has every word of the query, in any order, ignoring case and accents.</summary>
    /// <param name="kind">Null looks at every kind.</param>
    public IReadOnlyList<Clip> Find(string query, ClipKind? kind)
    {
        var words = query.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        return [.. Items.Where(i => (kind is null || i.Kind == kind) && words.All(word => Has(i, word)))];
    }

    /// <summary>An image has no text to look at.</summary>
    private static bool Has(Clip clip, string word) =>
        clip.Kind != ClipKind.Image
        && System.Globalization.CultureInfo.InvariantCulture.CompareInfo.IndexOf(
            clip.Text, word, System.Globalization.CompareOptions.IgnoreCase | System.Globalization.CompareOptions.IgnoreNonSpace) >= 0;

    /// <summary>The oldest ones leave first. The pinned ones and the one just copied stay.</summary>
    private static ImmutableList<Clip> Trim(ImmutableList<Clip> items)
    {
        while (items.Count > MaxItems || items.Sum(i => i.Bytes) > MaxBytes)
        {
            var oldest = items.FindLastIndex(i => !i.IsPinned);
            if (oldest <= 0)
            {
                break;
            }

            items = items.RemoveAt(oldest);
        }

        return items;
    }

    private void Set(ImmutableList<Clip> items)
    {
        Items = [.. items.OrderByDescending(i => i.IsPinned).ThenByDescending(i => i.CopiedAt)];
        Changed?.Invoke(this, EventArgs.Empty);
    }
}
