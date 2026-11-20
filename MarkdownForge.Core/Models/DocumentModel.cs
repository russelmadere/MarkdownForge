namespace MarkdownForge.Core.Models
{
    public sealed class DocumentModel
    {
        public List<MarkdownElement> Elements { get; init; } = new List<MarkdownElement>();
    }
}
