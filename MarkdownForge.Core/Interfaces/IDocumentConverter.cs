namespace MarkdownForge.Core.Interfaces
{
    public interface IDocumentConverter
    {
        Task Convert(string markdownFilePath, string outputFilePath);
    }
}
