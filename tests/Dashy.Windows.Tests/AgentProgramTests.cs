using System.Text;
using Dashy.Windows.Agents;

namespace Dashy.Windows.Tests;

public sealed class AgentProgramTests
{
    [Fact]
    public async Task Reads_a_message_by_its_length_in_bytes()
    {
        using var stream = Of("Content-Length: 4\r\nOther: 1\r\n\r\n\"é\"rest");
        Assert.Equal("\"é\"", await AgentProgram.ReadMessageAsync(stream, TestContext.Current.CancellationToken));
    }

    [Theory]
    [InlineData("Content-Length: -1\r\n\r\n{}")]
    [InlineData("Content-Length: 99999999999\r\n\r\n{}")]
    [InlineData("Content-Length: 50\r\n\r\n{}")]
    [InlineData("")]
    public async Task Refuses_a_message_that_is_not_whole(string text)
    {
        using var stream = Of(text);
        await Assert.ThrowsAnyAsync<IOException>(() => AgentProgram.ReadMessageAsync(stream, TestContext.Current.CancellationToken));
    }

    private static MemoryStream Of(string text) => new(Encoding.UTF8.GetBytes(text));
}
