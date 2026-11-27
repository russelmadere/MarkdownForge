using MarkdownForge.Core.Models;

namespace MarkdownForge.Core.Interfaces
{
    public interface IImageInspector
    {
        ImageInfo Inspect(byte[] imageData);
    }
}
