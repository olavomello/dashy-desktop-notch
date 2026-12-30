using System.Globalization;
using System.Text;

namespace Dashy.Core.Prompter;

/// <summary>Takes the words out of rich text, for the systems that have nothing that does it.</summary>
public static class RichText
{
    /// <summary>What these letters mean in the usual one-byte text, from 0x80 on. The others are the same as in Unicode.</summary>
    private const string Special = "€\u0081‚ƒ„…†‡ˆ‰Š‹Œ\u008DŽ\u008F\u0090‘’“”•–—˜™š›œ\u009DžŸ";

    /// <summary>Groups that hold something else than what is read.</summary>
    private static readonly HashSet<string> Hidden =
        ["fonttbl", "colortbl", "stylesheet", "info", "pict", "object", "header", "headerl", "headerr", "headerf", "footer", "footerl", "footerr", "footerf", "footnote", "fldinst", "listtext"];

    private static readonly Dictionary<string, char> Marks = new()
    {
        ["par"] = '\n',
        ["line"] = '\n',
        ["sect"] = '\n',
        ["page"] = '\n',
        ["row"] = '\n',
        ["tab"] = ' ',
        ["cell"] = ' ',
        ["emdash"] = '—',
        ["endash"] = '–',
        ["lquote"] = '‘',
        ["rquote"] = '’',
        ["ldblquote"] = '“',
        ["rdblquote"] = '”',
        ["bullet"] = '•',
    };

    /// <exception cref="InvalidDataException">It is not rich text.</exception>
    public static string Read(string rich)
    {
        if (!rich.StartsWith(@"{\rtf", StringComparison.Ordinal))
        {
            throw new InvalidDataException("Not rich text.");
        }

        var text = new StringBuilder();
        var outer = new Stack<Group>();
        var group = new Group(IsHidden: false, Spare: 1);
        var toSkip = 0;
        for (var i = 0; i < rich.Length; i++)
        {
            switch (rich[i])
            {
                case '{':
                    outer.Push(group);
                    break;
                case '}':
                    group = outer.TryPop(out var before) ? before : throw new InvalidDataException("Damaged rich text.");
                    toSkip = 0;
                    break;
                case '\\':
                    var control = Control.At(rich, i);
                    i = control.End;
                    Obey(control);
                    break;
                case '\r' or '\n':
                    break;
                default:
                    Add(rich[i]);
                    break;
            }
        }

        return text.ToString();

        void Obey(Control control)
        {
            switch (control.Word)
            {
                case "*":
                    group = group with { IsHidden = true };
                    break;
                case "'":
                    Add(control.Number is >= 0x80 and < 0xA0 and var code ? Special[code - 0x80] : (char)control.Number);
                    break;
                case "uc":
                    group = group with { Spare = Math.Max(control.Number, 0) };
                    break;
                case "u":
                    toSkip = 0;
                    Add(unchecked((char)control.Number));

                    // What follows is the same letter for programs that do not know this one.
                    toSkip = group.Spare;
                    break;
                case { Length: 1 } symbol when !char.IsAsciiLetter(symbol[0]):
                    Add(symbol[0] == '~' ? ' ' : symbol[0]);
                    break;
                case var word when Marks.TryGetValue(word, out var mark):
                    toSkip = 0;
                    Add(mark);
                    break;
                case var word when Hidden.Contains(word):
                    group = group with { IsHidden = true };
                    break;
            }
        }

        void Add(char letter)
        {
            if (toSkip > 0)
            {
                toSkip--;
            }
            else if (!group.IsHidden)
            {
                text.Append(letter);
            }
        }
    }

    /// <param name="Spare">How many letters stand in for one that not every program knows.</param>
    private readonly record struct Group(bool IsHidden, int Spare);

    /// <param name="End">Its last letter.</param>
    private readonly record struct Control(string Word, int Number, int End)
    {
        public static Control At(string rich, int slash)
        {
            var start = slash + 1;
            if (start >= rich.Length)
            {
                return new("", 0, slash);
            }

            if (rich[start] is '\r' or '\n')
            {
                return new("par", 0, start);
            }

            if (rich[start] == '\'')
            {
                return start + 2 < rich.Length && int.TryParse(rich.AsSpan(start + 1, 2), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out var code)
                    ? new("'", code, start + 2)
                    : throw new InvalidDataException("Damaged rich text.");
            }

            if (!char.IsAsciiLetter(rich[start]))
            {
                // A hint of where a word may break is not a letter.
                return new(rich[start] is '-' or '_' or ':' or '|' ? "" : rich[start].ToString(), 0, start);
            }

            var end = start;
            while (end < rich.Length && char.IsAsciiLetter(rich[end]))
            {
                end++;
            }

            var word = rich[start..end];
            var digits = end;
            if (end < rich.Length && rich[end] == '-')
            {
                end++;
            }

            while (end < rich.Length && char.IsAsciiDigit(rich[end]))
            {
                end++;
            }

            _ = int.TryParse(rich.AsSpan(digits, end - digits), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var number);

            // One space ends the word, and is not part of the text.
            return new(word, number, end < rich.Length && rich[end] == ' ' ? end : end - 1);
        }
    }
}
