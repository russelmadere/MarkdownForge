using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using MarkdownForge.Core.Exceptions;
using MarkdownForge.Core.Options;
using MarkdownForge.Infrastructure.Services;
using MarkdownForge.Markdown.Services;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Writer = MarkdownForge.OpenXml.Services.OpenXmlWriter;

namespace MarkdownForge.Integration.Tests;

public sealed class MarkdownToWordTests : IDisposable
{
    private readonly DirectoryInfo _directory = Directory.CreateTempSubdirectory("MarkdownForge-");
    private readonly MarkdownConverter _converter = new(
        new FileReader(), new MarkdigParser(), new Writer(Options.Create(new WordProcessorStylingOptions())),
        new FileWriter(), NullLogger<MarkdownConverter>.Instance);

    private string InputPath => Path.Combine(_directory.FullName, "input file.md");
    private string OutputPath => Path.Combine(_directory.FullName, "output file.docx");

    [Fact]
    public async Task Convert_WritesWordDocumentWithMarkdownFormatting()
    {
        await File.WriteAllTextAsync(InputPath, """
            # Release notes

            **Ready** for [review](https://example.org/review).

            1. First
            2. Second

            - [x] Done
            - [ ] Pending

            | Feature | Count |
            | :------ | ----: |
            | Tables  |     1 |
            """);

        await _converter.Convert(InputPath, OutputPath);

        using var document = WordprocessingDocument.Open(OutputPath, false);
        var main = document.MainDocumentPart!;
        var body = main.Document!.Body!;
        var paragraphs = body.Elements<Paragraph>().ToArray();
        Assert.Equal("Release notes", paragraphs[0].InnerText);
        Assert.Equal("Heading1", paragraphs[0].ParagraphProperties!.ParagraphStyleId!.Val!.Value);
        var boldRun = Assert.Single(paragraphs[1].Elements<Run>(), run => run.RunProperties?.Bold is not null);
        Assert.Equal("Ready", boldRun.InnerText);
        var link = Assert.Single(paragraphs[1].Elements<Hyperlink>());
        Assert.Equal("review", link.InnerText);
        var relationship = Assert.Single(main.HyperlinkRelationships);
        Assert.Equal(link.Id!.Value, relationship.Id);
        Assert.Equal(new Uri("https://example.org/review"), relationship.Uri);

        Assert.Collection(paragraphs.Skip(2),
            first => Assert.Equal("First", first.InnerText),
            second => Assert.Equal("Second", second.InnerText),
            done => Assert.Equal("\u2611 Done", done.InnerText),
            pending => Assert.Equal("\u2610 Pending", pending.InnerText));
        var firstId = paragraphs[2].ParagraphProperties!.NumberingProperties!.NumberingId!.Val!.Value;
        Assert.Equal(firstId, paragraphs[3].ParagraphProperties!.NumberingProperties!.NumberingId!.Val!.Value);

        var table = Assert.Single(body.Elements<Table>());
        Assert.Collection(table.Elements<TableRow>(),
            header => Assert.Equal(new[] { "Feature", "Count" }, header.Elements<TableCell>().Select(cell => cell.InnerText)),
            row =>
            {
                Assert.Equal(new[] { "Tables", "1" }, row.Elements<TableCell>().Select(cell => cell.InnerText));
                var count = row.Elements<TableCell>().Last().GetFirstChild<Paragraph>()!;
                Assert.Equal(JustificationValues.Right, count.ParagraphProperties!.Justification!.Val!.Value);
            });
    }

    [Fact]
    public async Task Convert_WhenInputIsMissing_DoesNotCreateOutput()
    {
        await Assert.ThrowsAsync<ConversionException>(() => _converter.Convert(InputPath, OutputPath));

        Assert.False(File.Exists(OutputPath));
    }

    [Fact]
    public async Task Convert_WhenOutputExists_PreservesExistingFile()
    {
        await File.WriteAllTextAsync(InputPath, "# New content");
        byte[] original = [0x01, 0x02, 0x03];
        await File.WriteAllBytesAsync(OutputPath, original);

        await Assert.ThrowsAsync<ConversionException>(() => _converter.Convert(InputPath, OutputPath));

        Assert.Equal(original, await File.ReadAllBytesAsync(OutputPath));
    }

    public void Dispose() => _directory.Delete(recursive: true);
}
