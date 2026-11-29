using MarkdownForge.Core.Models;
using MarkdownForge.Markdown.Services;

namespace MarkdownForge.Markdown.Tests;

public class MarkdigInlineTests
{
    private readonly MarkdigParser _parser = new();

    [Theory]
    [InlineData("**text**", InlineStyle.Bold)]
    [InlineData("_text_", InlineStyle.Italic)]
    [InlineData("~~text~~", InlineStyle.Strikethrough)]
    [InlineData("++text++", InlineStyle.Inserted)]
    [InlineData("==text==", InlineStyle.Marked)]
    [InlineData("~text~", InlineStyle.Subscript)]
    [InlineData("^text^", InlineStyle.Superscript)]
    public void Parse_PreservesInlineStyleAndChildText(string markdown, InlineStyle style)
    {
        var run = Assert.Single(ParseRuns(markdown));

        Assert.Equal(style, run.Style);
        AssertText(Assert.Single(run.Children!), "text");
    }

    [Fact]
    public void Parse_PreservesLinkDestinationAndNestedLabelFormatting()
    {
        var run = Assert.Single(ParseRuns("[**Guide**](https://example.com/guide)"));

        Assert.Equal(InlineStyle.Hyperlink, run.Style);
        Assert.Equal("https://example.com/guide", run.Url);
        var label = Assert.Single(run.Children!);
        Assert.Equal(InlineStyle.Bold, label.Style);
        AssertText(Assert.Single(label.Children!), "Guide");
    }

    [Theory]
    [InlineData("<https://example.com>")]
    [InlineData("https://example.com")]
    public void Parse_PreservesAutolinkUrlAndLabel(string markdown)
    {
        var run = Assert.Single(ParseRuns(markdown));

        Assert.Equal(InlineStyle.Hyperlink, run.Style);
        Assert.Equal("https://example.com", run.Url);
        AssertText(Assert.Single(run.Children!), "https://example.com");
    }

    [Fact]
    public void Parse_DistinguishesSoftBreaksHardBreaksAndInlineCode()
    {
        Assert.Collection(ParseRuns("first\nsecond  \n`x * y`"),
            run => AssertText(run, "first"),
            run => AssertText(run, " "),
            run => AssertText(run, "second"),
            run => Assert.Equal(InlineStyle.LineBreak, run.Style),
            run =>
            {
                Assert.Equal(InlineStyle.Code, run.Style);
                Assert.Equal("x * y", run.Content);
            });
    }

    private List<InlineElement> ParseRuns(string markdown) =>
        Assert.IsType<ParagraphElement>(Assert.Single(_parser.Parse(markdown).Elements)).Runs;

    private static void AssertText(InlineElement run, string text)
    {
        Assert.Equal(InlineStyle.Text, run.Style);
        Assert.Equal(text, run.Content);
    }
}
