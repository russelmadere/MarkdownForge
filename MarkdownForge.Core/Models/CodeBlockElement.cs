namespace MarkdownForge.Core.Models
{
    public sealed class CodeBlockElement : MarkdownElement
    {
        public required string Code { get; init; }
        public string? Language { get; init; }
    }
}
