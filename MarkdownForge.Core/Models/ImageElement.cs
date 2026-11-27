namespace MarkdownForge.Core.Models
{
    public sealed class ImageElement : MarkdownElement
    {
        public required byte[] ImageData { get; init; }
        public string? AltText { get; init; }
        public required int Width { get; init; }
        public required int Height { get; init; }
        public int Resolution { get; init; } = 96; // Default resolution
        public required string ContentType { get; init; } // e.g., "image/png", "image/jpeg"
    }
}
