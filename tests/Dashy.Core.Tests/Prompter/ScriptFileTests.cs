using System.IO.Compression;
using System.Text;
using Dashy.Core.Prompter;

namespace Dashy.Core.Tests.Prompter;

public sealed class ScriptFileTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("dashy-tests-").FullName;

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    [Theory]
    [InlineData("utf-8")]
    [InlineData("utf-16")]
    [InlineData("iso-8859-1")]
    public void Reads_plain_text_as_any_program_saves_it(string encoding)
    {
        var path = Path.Combine(_folder, "a.TXT");
        File.WriteAllText(path, "Olá, você\r\nfim ", Encoding.GetEncoding(encoding));

        Assert.Equal("Olá, você\nfim", Read(path));
    }

    [Fact]
    public void Reads_a_word_document()
    {
        var path = Document("""
            <w:p><w:r><w:t xml:space="preserve">Good </w:t></w:r><w:r><w:t>morning &amp; hi</w:t><w:tab/><w:t>you</w:t></w:r></w:p>
            <w:p/>
            <w:p><w:r><w:instrText>PAGE</w:instrText><w:t>One<w:br/></w:t><w:br/><w:t>two</w:t></w:r></w:p>
            """);

        Assert.Equal("Good morning & hi you\nOne\n\ntwo", Read(path));
    }

    [Fact]
    public void Passes_rich_text_on()
    {
        var path = Path.Combine(_folder, "a.rtf");
        File.WriteAllText(path, @"{\rtf1 hi}");

        Assert.Equal("[{\\rtf1 hi}]", ScriptFile.Read(path, t => $"[{t}]"));
    }

    [Theory]
    [InlineData("a.doc")]
    [InlineData("a.pdf")]
    [InlineData("a")]
    public void Refuses_other_kinds(string name) => Assert.Throws<InvalidDataException>(() => Read(Path.Combine(_folder, name)));

    [Fact]
    public void Refuses_what_is_damaged_or_too_large()
    {
        var notZip = Path.Combine(_folder, "b.docx");
        File.WriteAllText(notZip, "hello");
        Assert.Throws<InvalidDataException>(() => Read(notZip));
        Assert.Throws<InvalidDataException>(() => Read(Document("<w:p>")));
        Assert.Throws<InvalidDataException>(() => Read(Document(new string(' ', ScriptFile.MaxSize + 1))));

        var other = Path.Combine(_folder, "c.docx");
        using (ZipFile.Open(other, ZipArchiveMode.Create))
        {
        }

        Assert.Throws<InvalidDataException>(() => Read(other));
    }

    private static string Read(string path) => ScriptFile.Read(path, t => t);

    private string Document(string body)
    {
        var path = Path.Combine(_folder, $"{Guid.NewGuid()}.docx");
        using var archive = ZipFile.Open(path, ZipArchiveMode.Create);
        using var writer = new StreamWriter(archive.CreateEntry("word/document.xml").Open());
        writer.Write($"""<w:document xmlns:w="http://schemas.openxmlformats.org/wordprocessingml/2006/main"><w:body>{body}</w:body></w:document>""");
        return path;
    }
}
