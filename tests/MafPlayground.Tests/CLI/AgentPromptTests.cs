using MafPlayground.CLI.Inspection;

namespace MafPlayground.Tests;

public sealed class AgentPromptTests
{
    [Theory]
    [InlineData("""{"message":"hello"}""")]
    [InlineData("""{"Message":"hello"}""")]
    [InlineData("\"hello\"")]
    public void Read_ReturnsTheMessage(string json)
    {
        Assert.Equal("hello", AgentPrompt.Read(json));
    }

    [Theory]
    [InlineData("""{"message":""}""")]
    [InlineData("""{"message":42}""")]
    [InlineData("""{"text":"hello"}""")]
    [InlineData("[]")]
    public void Read_RejectsInputWithoutANonEmptyMessage(string json)
    {
        Assert.Throws<ArgumentException>(() => AgentPrompt.Read(json));
    }
}
