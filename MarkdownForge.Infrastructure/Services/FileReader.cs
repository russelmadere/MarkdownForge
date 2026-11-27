using MarkdownForge.Core.Exceptions;
using MarkdownForge.Core.Interfaces;

namespace MarkdownForge.Infrastructure.Services
{
    public class FileReader : IFileReader
    {
        public async Task<string> ReadTextAsync(string path, CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                throw new ArgumentException("Path cannot be null or empty.", nameof(path));

            }

            try
            {
                string results;
                results = await File.ReadAllTextAsync(path, cancellationToken);
                return results;

            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                throw new ConversionException($"An error occurred while reading the file - {path}.", ex);

            }

        }
    }
}
