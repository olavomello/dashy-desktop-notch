using System.Collections.Immutable;

namespace Dashy.Core.Focus;

public sealed record TaskItem(Guid Id, string Text, bool IsDone);

public sealed record TaskData
{
    public ImmutableList<TaskItem> Items { get; init; } = [];

    /// <summary>Drops entries that a hand-edited file could make unusable.</summary>
    public TaskData Sanitize() => new()
    {
        Items = (Items ?? []).Where(t => t is { Text.Length: > 0 }).DistinctBy(t => t.Id).ToImmutableList(),
    };
}

/// <summary>Simple list: what is left to do comes first, and what is done goes to the end.</summary>
public sealed class TaskList(TaskData initial)
{
    public const int MaxTextLength = 200;
    public const int MaxItems = 200;

    public event EventHandler? Changed;

    public TaskData Data { get; private set; } = initial;

    /// <summary>Returns false when the text is empty or the list is full.</summary>
    public bool Add(string text)
    {
        var clean = string.Join(' ', text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        if (clean.Length == 0 || Data.Items.Count >= MaxItems)
        {
            return false;
        }

        var item = new TaskItem(Guid.NewGuid(), clean[..Math.Min(clean.Length, MaxTextLength)], IsDone: false);
        Set(Data.Items.Insert(FirstDone(Data.Items), item));
        return true;
    }

    public void Toggle(Guid id)
    {
        if (Data.Items.Find(t => t.Id == id) is { } item)
        {
            var others = Data.Items.Remove(item);
            Set(others.Insert(FirstDone(others), item with { IsDone = !item.IsDone }));
        }
    }

    public void Remove(Guid id) => Set(Data.Items.RemoveAll(t => t.Id == id));

    private static int FirstDone(ImmutableList<TaskItem> items) =>
        items.FindIndex(t => t.IsDone) is var index and >= 0 ? index : items.Count;

    private void Set(ImmutableList<TaskItem> items)
    {
        Data = new TaskData { Items = items };
        Changed?.Invoke(this, EventArgs.Empty);
    }
}
