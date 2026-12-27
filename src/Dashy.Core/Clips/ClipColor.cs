using System.Globalization;
using System.Text.RegularExpressions;

namespace Dashy.Core.Clips;

/// <summary>A color written the way design tools and style sheets do. Transparency is left out.</summary>
public readonly partial record struct ClipColor(byte Red, byte Green, byte Blue)
{
    private const int LongestColor = 40;

    /// <summary>True when black text reads better on it than white.</summary>
    public bool IsLight => (0.299 * Red) + (0.587 * Green) + (0.114 * Blue) > 140;

    public static bool TryParse(string text, out ClipColor color)
    {
        color = default;
        if (text.Length > LongestColor)
        {
            return false;
        }

        var trimmed = text.Trim();
        if (Hex().Match(trimmed) is { Success: true } hex)
        {
            return TryParseHex(hex.Groups[1].Value, out color);
        }

        return Rgb().Match(trimmed) is { Success: true } rgb
            && byte.TryParse(rgb.Groups[1].Value, NumberStyles.None, CultureInfo.InvariantCulture, out var red)
            && byte.TryParse(rgb.Groups[2].Value, NumberStyles.None, CultureInfo.InvariantCulture, out var green)
            && byte.TryParse(rgb.Groups[3].Value, NumberStyles.None, CultureInfo.InvariantCulture, out var blue)
            && Set(out color, new(red, green, blue));
    }

    private static bool TryParseHex(string digits, out ClipColor color)
    {
        color = default;
        if (digits.Length == 3)
        {
            // "#123" is more often the number of an issue than a color, but "#333" is not.
            if (digits.All(char.IsAsciiDigit) && digits.Distinct().Count() > 1)
            {
                return false;
            }

            digits = string.Concat(digits.Select(d => new string(d, 2)));
        }

        return Set(out color, new(Pair(0), Pair(2), Pair(4)));

        byte Pair(int start) => byte.Parse(digits.AsSpan(start, 2), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture);
    }

    private static bool Set(out ClipColor color, ClipColor value)
    {
        color = value;
        return true;
    }

    [GeneratedRegex("^#([0-9a-f]{3}|[0-9a-f]{6}|[0-9a-f]{8})$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Hex();

    [GeneratedRegex(@"^rgba?\(\s*(\d{1,3})\s*[, ]\s*(\d{1,3})\s*[, ]\s*(\d{1,3})\s*([,/]\s*[\d.]+%?\s*)?\)$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Rgb();
}
