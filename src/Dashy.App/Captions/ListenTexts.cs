namespace Dashy.App.Captions;

/// <summary>What the captions say that is not the same in every system.</summary>
/// <param name="Quiet">While nothing was said yet.</param>
internal sealed record ListenTexts(string CannotRun, string CannotHear, string Quiet)
{
    public static readonly ListenTexts OfWindows = new(Strings.ListenCannotRun, Strings.ListenCannotHear, Strings.Listening);
}
