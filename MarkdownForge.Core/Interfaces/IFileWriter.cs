namespace MarkdownForge.Core.Interfaces
{
    public interface IFileWriter
    {
        Task WriteBytesAsync(string path, byte[] content, CancellationToken cancellationToken = default);
    }
}
