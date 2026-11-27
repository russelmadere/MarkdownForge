namespace MarkdownForge.Core.Interfaces
{
    public interface IDocumentConverter
    {
        void Convert(string markdownFilePath, string outputFilePath);
    }
}
