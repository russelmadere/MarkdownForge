namespace MarkdownForge.Core.Models
{
    public sealed class HeadingElement : MarkdownElement
    {
        public required List<InlineElement> Runs { get; init; }
        public int Level { get; init; }
    }
}
