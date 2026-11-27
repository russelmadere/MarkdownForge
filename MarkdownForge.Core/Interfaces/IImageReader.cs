namespace MarkdownForge.Core.Interfaces
{
    public interface IImageReader
    {
        bool CanHandle(string path);
        byte[] ReadImage(string path);
    }
}
