using System.Text;

namespace Dashy.Core.Calendar;

/// <summary>One line of an iCal file: name, parameters and value.</summary>
internal sealed record IcsProperty(string Name, IReadOnlyDictionary<string, string> Parameters, string Value)
{
    /// <summary>Joins folded lines and splits each one. Lines that make no sense are skipped.</summary>
    public static IEnumerable<IcsProperty> ReadAll(string text)
    {
        var line = new StringBuilder();
        using var reader = new StringReader(text);
        while (reader.ReadLine() is { } next)
        {
            if (next.Length > 0 && next[0] is ' ' or '\t')
            {
                line.Append(next, 1, next.Length - 1);
                continue;
            }

            if (Parse(line.ToString()) is { } property)
            {
                yield return property;
            }

            line.Clear().Append(next);
        }

        if (Parse(line.ToString()) is { } last)
        {
            yield return last;
        }
    }

    /// <summary>The value of a text property, without its escapes.</summary>
    public static string Unescape(string value)
    {
        if (!value.Contains('\\'))
        {
            return value;
        }

        var text = new StringBuilder(value.Length);
        for (var i = 0; i < value.Length; i++)
        {
            if (value[i] == '\\' && i + 1 < value.Length)
            {
                i++;
                text.Append(value[i] is 'n' or 'N' ? '\n' : value[i]);
            }
            else
            {
                text.Append(value[i]);
            }
        }

        return text.ToString();
    }

    private static IcsProperty? Parse(string line)
    {
        // Quoted parameters may contain the separators.
        var parts = new List<string>();
        var start = 0;
        var isQuoted = false;
        for (var i = 0; i < line.Length; i++)
        {
            if (line[i] == '"')
            {
                isQuoted = !isQuoted;
            }
            else if (!isQuoted && line[i] is ';' or ':')
            {
                parts.Add(line[start..i]);
                start = i + 1;
                if (line[i] == ':')
                {
                    return Create(parts, line[start..]);
                }
            }
        }

        return null;
    }

    private static IcsProperty Create(List<string> parts, string value)
    {
        var parameters = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var part in parts.Skip(1))
        {
            var separator = part.IndexOf('=');
            if (separator > 0)
            {
                parameters[part[..separator]] = part[(separator + 1)..].Trim('"');
            }
        }

        return new IcsProperty(parts[0].ToUpperInvariant(), parameters, value);
    }
}
