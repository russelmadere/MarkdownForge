namespace MarkdownForge.Core.Interfaces
{
    public interface IFileReader
    {
        Task<string> ReadTextAsync(string path, CancellationToken cancellationToken = default);
    }
}
