namespace MarkdownForge.Core.Models
{
    public sealed class BlockQuoteElement : MarkdownElement
    {
        public required List<MarkdownElement> Elements { get; init; } = new List<MarkdownElement>();
        public AlertKind? Kind { get; init; }
    }
}
