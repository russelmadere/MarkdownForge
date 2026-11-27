namespace MarkdownForge.Core.Models
{
    public sealed class ListElement : MarkdownElement
    {
        public required ListType Type { get; init; }
        public required IEnumerable<ListItemElement> Items { get; init; }
    }
}
