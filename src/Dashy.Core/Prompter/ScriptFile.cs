using System.IO.Compression;
using System.Text;
using System.Xml;

namespace Dashy.Core.Prompter;

/// <summary>Takes the text out of the files that people write scripts in.</summary>
public static class ScriptFile
{
    /// <summary>In bytes, once unpacked.</summary>
    public const int MaxSize = 20 * 1024 * 1024;

    private const string Word = "http://schemas.openxmlformats.org/wordprocessingml/2006/main";
    private const string StrictWord = "http://purl.oclc.org/ooxml/wordprocessingml/main";

    /// <summary>What can be read, in the order the dialog shows it.</summary>
    public static readonly IReadOnlyList<string> Extensions = [".txt", ".docx", ".md", ".rtf"];

    public static bool CanRead(string path) => Extensions.Contains(Path.GetExtension(path), StringComparer.OrdinalIgnoreCase);

    /// <param name="readRichText">Turns RTF into text, which each interface does its own way.</param>
    /// <exception cref="InvalidDataException">The file is too large, damaged or of another kind.</exception>
    /// <exception cref="IOException">The file could not be read.</exception>
    /// <exception cref="UnauthorizedAccessException">The file is not for this user.</exception>
    public static string Read(string path, Func<string, string> readRichText)
    {
        if (!CanRead(path))
        {
            throw new InvalidDataException("Not a kind of file with a script.");
        }

        using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        var text = Path.GetExtension(path).ToUpperInvariant() switch
        {
            ".DOCX" => ReadDocument(file),
            ".RTF" => readRichText(ReadText(file)),
            _ => ReadText(file),
        };
        return Script.Limit(text.ReplaceLineEndings("\n").Replace("\0", "", StringComparison.Ordinal).Trim());
    }

    private static string ReadText(Stream file)
    {
        var bytes = ReadAll(file);
        try
        {
            using var reader = new StreamReader(new MemoryStream(bytes), new UTF8Encoding(false, throwOnInvalidBytes: true), detectEncodingFromByteOrderMarks: true);
            return reader.ReadToEnd();
        }
        catch (DecoderFallbackException)
        {
            // Older programs save one byte for each letter.
            return Encoding.Latin1.GetString(bytes);
        }
    }

    private static string ReadDocument(Stream file)
    {
        using var archive = new ZipArchive(file, ZipArchiveMode.Read);
        var entry = archive.GetEntry("word/document.xml") ?? throw new InvalidDataException("Not a Word document.");
        using var packed = entry.Open();
        using var body = new MemoryStream(ReadAll(packed));
        try
        {
            using var reader = XmlReader.Create(body, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null });
            return ReadBody(reader);
        }
        catch (XmlException e)
        {
            throw new InvalidDataException("Damaged document.", e);
        }
    }

    private static string ReadBody(XmlReader reader)
    {
        var text = new StringBuilder();
        var isText = false;
        while (reader.Read())
        {
            if (reader.NodeType is XmlNodeType.Text or XmlNodeType.SignificantWhitespace or XmlNodeType.Whitespace)
            {
                _ = isText ? text.Append(reader.Value) : text;
                continue;
            }

            if (reader.NamespaceURI is not (Word or StrictWord))
            {
                continue;
            }

            var isStart = reader.NodeType == XmlNodeType.Element;
            switch (reader.LocalName)
            {
                case "t":
                    isText = isStart && !reader.IsEmptyElement;
                    break;
                case "tab" when isStart:
                    text.Append(' ');
                    break;
                case "br" or "cr" when isStart:
                case "p" when !isStart:
                    text.Append('\n');
                    break;
            }
        }

        return text.ToString();
    }

    /// <summary>A small packed file can hide a huge one, so what counts is what comes out.</summary>
    private static byte[] ReadAll(Stream source)
    {
        using var all = new MemoryStream();
        var buffer = new byte[64 * 1024];
        while (source.Read(buffer) is var count and > 0)
        {
            if (all.Length + count > MaxSize)
            {
                throw new InvalidDataException("Too large.");
            }

            all.Write(buffer, 0, count);
        }

        return all.ToArray();
    }
}
