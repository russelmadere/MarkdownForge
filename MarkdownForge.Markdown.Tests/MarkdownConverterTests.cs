using MarkdownForge.Core.Interfaces;
using MarkdownForge.Core.Models;
using MarkdownForge.Markdown.Services;
using Microsoft.Extensions.Logging.Abstractions;

namespace MarkdownForge.Markdown.Tests;

public class MarkdownConverterTests
{
    [Fact]
    public async Task Convert_PassesContentModelAndBytesThroughPipeline()
    {
        var pipeline = new Pipeline();
        var converter = CreateConverter(pipeline);

        await converter.Convert("input.md", "output.docx");

        Assert.Equal(new[] { "read", "parse", "render", "write" }, pipeline.Calls);
    }

    [Theory]
    [InlineData("read")]
    [InlineData("parse")]
    [InlineData("render")]
    [InlineData("write")]
    public async Task Convert_PropagatesFailureAndStopsAtFailedStage(string stage)
    {
        var pipeline = new Pipeline { FailingStage = stage };
        var converter = CreateConverter(pipeline);

        var error = await Assert.ThrowsAsync<InvalidOperationException>(
            () => converter.Convert("input.md", "output.docx"));

        Assert.Same(pipeline.Failure, error);
        Assert.Equal(stage, pipeline.Calls.Last());
        Assert.Single(pipeline.Calls, call => call == stage);
    }

    private static MarkdownConverter CreateConverter(Pipeline pipeline) =>
        new(pipeline, pipeline, pipeline, pipeline, NullLogger<MarkdownConverter>.Instance);

    private sealed class Pipeline : IFileReader, IMarkdownParser, IDocumentWriter, IFileWriter
    {
        private const string Markdown = "# Title";
        private readonly DocumentModel _model = new();
        private readonly byte[] _bytes = [1, 2, 3];

        public List<string> Calls { get; } = [];
        public string? FailingStage { get; init; }
        public InvalidOperationException Failure { get; } = new("Conversion stage failed.");

        public Task<string> ReadTextAsync(string path, CancellationToken cancellationToken)
        {
            Assert.Equal("input.md", path);
            Calls.Add("read");
            return FailingStage == "read" ? Task.FromException<string>(Failure) : Task.FromResult(Markdown);
        }

        public DocumentModel Parse(string markdown)
        {
            Assert.Equal(Markdown, markdown);
            Reach("parse");
            return _model;
        }

        public byte[] Write(DocumentModel document)
        {
            Assert.Same(_model, document);
            Reach("render");
            return _bytes;
        }

        public Task WriteBytesAsync(string path, byte[] content, CancellationToken cancellationToken)
        {
            Assert.Equal("output.docx", path);
            Assert.Equal(_bytes, content);
            Calls.Add("write");
            return FailingStage == "write" ? Task.FromException(Failure) : Task.CompletedTask;
        }

        private void Reach(string stage)
        {
            Calls.Add(stage);
            if (FailingStage == stage)
            {
                throw Failure;
            }
        }
    }
}
