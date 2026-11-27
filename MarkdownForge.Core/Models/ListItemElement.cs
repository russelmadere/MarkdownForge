namespace MarkdownForge.Core.Models
{
    public sealed class ListItemElement : MarkdownElement
    {
        public required List<InlineElement> Runs { get; init; } = new List<InlineElement>();
        public List<MarkdownElement> NestedElements { get; init; } = new List<MarkdownElement>();

        // Indicates whether the list item is checked (for task lists). Null if not a task list item.
        public bool? IsChecked { get; init; }
    }
}
