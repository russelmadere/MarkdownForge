namespace MarkdownForge.Core.Models
{
    public sealed class TableElement : MarkdownElement
    {
        public required IEnumerable<TableRowElement> Rows { get; init; } = new List<TableRowElement>();
        public List<TableColumnAlignment> ColumnAlignments { get; init; } = new List<TableColumnAlignment>();
    }
}
