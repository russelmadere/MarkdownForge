using MarkdownForge.Core.Exceptions;
using MarkdownForge.Core.Interfaces;

namespace MarkdownForge.Infrastructure.Services
{
    public sealed class LocalImageReader : IImageReader
    {
        public bool CanHandle(string path)
        {
            if (path.StartsWith("data:", StringComparison.OrdinalIgnoreCase))
            {
                return false;

            }

            if (Uri.TryCreate(path, UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps))
            {
                return false;

            }

            return true;
        }

        public byte[] ReadImage(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                throw new ArgumentException("Path cannot be null or whitespace.", nameof(path));

            }

            try
            {
                return File.ReadAllBytes(path);

            }
            catch (Exception ex) 
            {
                throw new ConversionException($"Failed to read image from path: {path}", ex);

            }
        }
    }
}
