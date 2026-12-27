namespace Dashy.Core.Clips;

public enum ClipKind
{
    Text,
    Link,
    Color,
    Image,
    Files,
}

/// <summary>Something the user copied.</summary>
/// <param name="Text">The text itself, one path per line for files, or what identifies an image.</param>
public sealed record Clip(Guid Id, ClipKind Kind, string Text, DateTimeOffset CopiedAt)
{
    /// <summary>The picture as PNG. Only for images.</summary>
    public ReadOnlyMemory<byte> Image { get; init; }

    public bool IsPinned { get; init; }

    public IReadOnlyList<string> Paths => Kind == ClipKind.Files ? Text.Split('\n') : [];

    internal long Bytes => (Text.Length * sizeof(char)) + Image.Length;

    public static Clip FromText(string text, DateTimeOffset now) => new(Guid.NewGuid(), KindOf(text), text, now);

    public static Clip FromFiles(IEnumerable<string> paths, DateTimeOffset now) =>
        new(Guid.NewGuid(), ClipKind.Files, string.Join('\n', paths), now);

    public static Clip FromImage(ReadOnlyMemory<byte> png, DateTimeOffset now) =>
        new(Guid.NewGuid(), ClipKind.Image, Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(png.Span)), now) { Image = png };

    internal bool IsSameAs(Clip other) => Kind == other.Kind && string.Equals(Text, other.Text, StringComparison.Ordinal);

    private static ClipKind KindOf(string text) =>
        ClipColor.TryParse(text, out _) ? ClipKind.Color
        : ClipLink.TryParse(text) is not null ? ClipKind.Link
        : ClipKind.Text;
}
