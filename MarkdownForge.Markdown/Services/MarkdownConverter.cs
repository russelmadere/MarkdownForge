using MarkdownForge.Core.Interfaces;
using Microsoft.Extensions.Logging;

namespace MarkdownForge.Markdown.Services
{
    public sealed class MarkdownConverter : IDocumentConverter
    {
        private readonly IFileReader _fileReader;
        private readonly IMarkdownParser _markdownParser;
        private readonly IDocumentWriter _documentWriter;
        private readonly IFileWriter _fileWriter;
        private readonly ILogger<MarkdownConverter> _logger;

        public async Task Convert(string markdownFilePath, string outputFilePath)
        {
            _logger.LogInformation("Starting conversion of {MarkdownFilePath} to {OutputFilePath}", markdownFilePath, outputFilePath);
            var markdownContent = await _fileReader.ReadTextAsync(markdownFilePath);

            var model = _markdownParser.Parse(markdownContent);
            _logger.LogInformation("Parsed markdown content into model with {ElementCount} elements", model.Elements.Count);

            var bytes = _documentWriter.Write(model);
            _logger.LogInformation("Converted model to document with {ByteCount} bytes", bytes.Length);

            await _fileWriter.WriteBytesAsync(outputFilePath, bytes);
            _logger.LogInformation("Successfully wrote document to {OutputFilePath}", outputFilePath);
        }

        public MarkdownConverter(IFileReader fileReader, IMarkdownParser markdownParser, IDocumentWriter documentWriter, IFileWriter fileWriter, ILogger<MarkdownConverter> logger)
        {
            _fileReader = fileReader;
            _markdownParser = markdownParser;
            _documentWriter = documentWriter;
            _fileWriter = fileWriter;
            _logger = logger;
        }
    }

}
