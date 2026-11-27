namespace MarkdownForge.Core.Models
{
    public sealed class TableRowElement : MarkdownElement
    {
        public required List<ParagraphElement> Cells { get; init; } = new List<ParagraphElement>();
        public bool IsHeader { get; init; }
    }
}
