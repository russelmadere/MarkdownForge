using MarkdownForge.Core.Exceptions;
using MarkdownForge.Core.Interfaces;

namespace MarkdownForge.Infrastructure.Services
{
    public class FileWriter : IFileWriter
    {
        public async Task WriteBytesAsync(string path, byte[] content, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                throw new ArgumentException("Path cannot be null or empty.", nameof(path));

            }

            try
            {
                cancellationToken.ThrowIfCancellationRequested();

                await using var stream = new FileStream(
                    path,
                    FileMode.CreateNew,
                    FileAccess.Write,
                    FileShare.None,
                    bufferSize: 4096,
                    useAsync: true);

                await stream.WriteAsync(content.AsMemory(), cancellationToken);


            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                throw new ConversionException($"An error occurred while writing to the file - {path}.", ex);

            }
        }
    }
}
