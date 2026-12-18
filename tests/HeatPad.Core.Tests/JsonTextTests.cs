using HeatPad.Core;

namespace HeatPad.Core.Tests;

public sealed class JsonTextTests
{
    [Fact]
    public void Line_and_block_comments_are_removed()
    {
        const string json = "{ // line\n \"a\": 1, /* block\n more */ \"b\": 2 }";

        Assert.Equal("{ \n \"a\": 1, \n \"b\": 2 }", JsonText.StripComments(json));
    }

    [Fact]
    public void Comment_marks_inside_a_string_stay()
    {
        const string json = "{ \"url\": \"http://localhost:8085/data.json\", \"q\": \"a \\\" /* b\" }";

        Assert.Equal(json, JsonText.StripComments(json));
    }

    [Theory]
    [InlineData("{ /* open ")]
    [InlineData("{ \"a\": \"open ")]
    public void Unclosed_comment_or_string_is_rejected(string json)
    {
        Assert.Throws<FormatException>(() => JsonText.StripComments(json));
    }
}
