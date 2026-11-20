namespace MarkdownForge.Core.Models
{
    public sealed class ParagraphElement : MarkdownElement
    {
        public required List<InlineElement> Runs { get; init; }
    }
}
