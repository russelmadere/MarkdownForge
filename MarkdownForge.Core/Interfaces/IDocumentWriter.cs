using MarkdownForge.Core.Models;

namespace MarkdownForge.Core.Interfaces
{
    public interface IDocumentWriter
    {
        byte[] Write(DocumentModel document);
    }
}
