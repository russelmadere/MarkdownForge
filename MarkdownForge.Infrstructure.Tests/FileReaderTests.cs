using MarkdownForge.Infrastructure.Services;

namespace MarkdownForge.Infrastructure.Tests
{
    public class FileReaderTests
    {
        [Fact]
        public async Task FileReader_SuccessfulFileRead()
        {
            string fileName = Path.Combine(Path.GetTempPath(),$"{Guid.NewGuid():N}.md");
            string testText = "# Café\r\nIt has two lines.";

            try
            {
                await File.WriteAllTextAsync(fileName, testText);

                var fileReader = new FileReader();
                string fileContents = await fileReader.ReadTextAsync(fileName, CancellationToken.None);

                Assert.Equal(testText, fileContents);
            }
            finally
            {
                File.Delete(fileName);
            }
        }
    }
}
