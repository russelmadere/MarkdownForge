using MarkdownForge.Core.Exceptions;
using MarkdownForge.Infrastructure.Services;

namespace MarkdownForge.Infrastructure.Tests
{
    public class FileWriterTests
    {
        [Theory]
        [InlineData(new byte[] { 0, 1, 127, 128, 255 })]
        [InlineData(new byte[] { })]
        public async Task WriteBytesAsync_CreatesFileWithExpectedBytes(byte[] content)
        {
            string path = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.docx");

            try
            {
                await new FileWriter().WriteBytesAsync(path, content);

                Assert.Equal(content, await File.ReadAllBytesAsync(path));
            }
            finally
            {
                File.Delete(path);
            }
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData(" \t")]
        public async Task WriteBytesAsync_RejectsBlankPath(string? path)
        {
            await Assert.ThrowsAsync<ArgumentException>(
                "path", () => new FileWriter().WriteBytesAsync(path!, [1]));
        }

        [Fact]
        public async Task WriteBytesAsync_RejectsOverwriteAndPreservesOriginalBytes()
        {
            string path = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.docx");
            byte[] original = [10, 20, 30];

            try
            {
                await File.WriteAllBytesAsync(path, original);

                var exception = await Assert.ThrowsAsync<ConversionException>(
                    () => new FileWriter().WriteBytesAsync(path, [99]));

                Assert.IsAssignableFrom<IOException>(exception.InnerException);
                Assert.Contains(path, exception.Message);
                Assert.Equal(original, await File.ReadAllBytesAsync(path));
            }
            finally
            {
                File.Delete(path);
            }
        }

        [Fact]
        public async Task WriteBytesAsync_WrapsMissingDirectoryError()
        {
            string path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"), "output.docx");

            var exception = await Assert.ThrowsAsync<ConversionException>(
                () => new FileWriter().WriteBytesAsync(path, [1]));

            Assert.IsType<DirectoryNotFoundException>(exception.InnerException);
            Assert.Contains(path, exception.Message);
        }

        [Fact]
        public async Task WriteBytesAsync_WithCanceledTokenDoesNotCreateFile()
        {
            string path = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.docx");
            var token = new CancellationToken(canceled: true);

            try
            {
                var exception = await Assert.ThrowsAnyAsync<OperationCanceledException>(
                    () => new FileWriter().WriteBytesAsync(path, [1], token));

                Assert.Equal(token, exception.CancellationToken);
                Assert.False(File.Exists(path));
            }
            finally
            {
                File.Delete(path);
            }
        }
    }
}
