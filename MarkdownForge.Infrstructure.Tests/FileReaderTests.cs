using MarkdownForge.Infrastructure.Services;

using MarkdownForge.Core.Exceptions;

namespace MarkdownForge.Infrastructure.Tests
{
    public class FileReaderTests
    {
        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData(" \t")]
        public async Task ReadTextAsync_RejectsBlankPath(string? path)
        {
            await Assert.ThrowsAsync<ArgumentException>(
                "path", () => new FileReader().ReadTextAsync(path!, CancellationToken.None));
        }

        [Fact]
        public async Task ReadTextAsync_WrapsMissingFileError()
        {
            string path = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.md");

            var exception = await Assert.ThrowsAsync<ConversionException>(
                () => new FileReader().ReadTextAsync(path, CancellationToken.None));

            Assert.IsType<FileNotFoundException>(exception.InnerException);
            Assert.Contains(path, exception.Message);
        }

        [Fact]
        public async Task ReadTextAsync_PropagatesCancellation()
        {
            string path = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.md");
            var token = new CancellationToken(canceled: true);

            var exception = await Assert.ThrowsAnyAsync<OperationCanceledException>(
                () => new FileReader().ReadTextAsync(path, token));

            Assert.Equal(token, exception.CancellationToken);
        }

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
