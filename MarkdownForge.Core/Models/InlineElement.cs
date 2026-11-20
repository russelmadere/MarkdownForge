namespace MarkdownForge.Core.Models
{
    public sealed class InlineElement
    {
        public required InlineStyle Style { get; init; }
        public string? Content { get; init; }
        public string? Url { get; init; }
        public List<InlineElement>? Children { get; init; } = new List<InlineElement>();
    }
}
