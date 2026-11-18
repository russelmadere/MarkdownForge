using MarkdownForge.Core.Interfaces;

namespace MarkdownForge.Infrastructure.Services
{
    public class FileReader : IFileReader
    {
        public async Task<string> ReadTextAsync(string path, CancellationToken cancellationToken)
        {
            string results;
            results = await File.ReadAllTextAsync(path, cancellationToken);
            return results;
        }
    }
}
