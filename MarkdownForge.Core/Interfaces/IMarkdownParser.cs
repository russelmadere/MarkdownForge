using MarkdownForge.Core.Models;

namespace MarkdownForge.Core.Interfaces
{
    public interface IMarkdownParser
    {
        DocumentModel Parse(string markdown);
    }
}
