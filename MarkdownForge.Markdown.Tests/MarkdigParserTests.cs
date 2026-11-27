namespace MarkdownForge.Markdown.Tests
{
    public class MarkdigParserTests
    {
        [Fact]
        public void Parse_RejectsNullMarkdown()
        {
            var parser = new Services.MarkdigParser();

            Assert.Throws<ArgumentNullException>("markdown", () => parser.Parse(null!));
        }

        [Theory]
        [InlineData("")]
        [InlineData(" \t\r\n\r\n")]
        public void Parse_EmptyOrWhitespaceMarkdownReturnsNoElements(string markdown)
        {
            var parser = new Services.MarkdigParser();

            var document = parser.Parse(markdown);

            Assert.Empty(document.Elements);
        }
    }
}
