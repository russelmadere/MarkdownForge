using MarkdownForge.Core.Exceptions;
using MarkdownForge.Core.Interfaces;

namespace MarkdownForge.Infrastructure.Services
{
    public sealed class Base64ImageReader : IImageReader
    {
        public bool CanHandle(string path)
        {
            return path.StartsWith("data:", StringComparison.OrdinalIgnoreCase) && path.Contains(";base64,");

        }

        public byte[] ReadImage(string path)
        {
            int commaIndex = path.IndexOf(',', StringComparison.OrdinalIgnoreCase);
            if (commaIndex <0 || !path[..commaIndex].Contains("base64", StringComparison.OrdinalIgnoreCase))
            {
                throw new ConversionException("The provided path is not a valid base64: {path[..Math.Min(50, path.Length)]}");
            }

            var base64Data = path.Substring(commaIndex + 1);

            try
            {
                return Convert.FromBase64String(base64Data);

            }
            catch (FormatException ex)
            {
                throw new ConversionException("The provided path is not a valid base64: {path[..Math.Min(50, path.Length)]}", ex);

            }

        }
    }
}
