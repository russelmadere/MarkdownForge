using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using MarkdownForge.Core.Models;
using MarkdownForge.Core.Options;
using Microsoft.Extensions.Options;
using Writer = MarkdownForge.OpenXml.Services.OpenXmlWriter;

namespace MarkdownForge.OpenXml.Tests;

public sealed class OpenXmlWriterTests
{
    [Fact]
    public void Write_AppliesHeadingStyleAndConfiguredFonts()
    {
        using var document = Write(new WordProcessorStylingOptions
        {
            BodyFontFamily = "Arial",
            CodeFontFamily = "Courier New",
            Heading2FontSize = 19
        }, new HeadingElement { Level = 2, Runs = [TextRun("Section")] });

        var main = document.MainDocumentPart!;
        var heading = Assert.Single(main.Document!.Body!.Elements<Paragraph>());
        Assert.Equal("Section", heading.InnerText);
        Assert.Equal("Heading2", heading.ParagraphProperties!.ParagraphStyleId!.Val!.Value);

        var styles = main.StyleDefinitionsPart!.Styles!.Elements<Style>()
            .ToDictionary(style => style.StyleId!.Value!);
        Assert.Equal("Arial", styles["Normal"].StyleRunProperties!.RunFonts!.Ascii!.Value);
        Assert.Equal("Courier New", styles["Code"].StyleRunProperties!.RunFonts!.Ascii!.Value);
        Assert.Equal("38", styles["Heading2"].StyleRunProperties!.FontSize!.Val!.Value);
    }

    [Fact]
    public void Write_PreservesNestedFormattingInsideHyperlink()
    {
        const string url = "https://example.org/reference";
        using var document = Write(new(),
            new ParagraphElement
            {
                Runs =
                [
                    Wrap(InlineStyle.Hyperlink, Wrap(InlineStyle.Bold,
                        Wrap(InlineStyle.Italic, new InlineElement { Style = InlineStyle.Code, Content = " Example " })), url),
                    new InlineElement { Style = InlineStyle.LineBreak },
                    TextRun("Next line")
                ]
            });

        var main = document.MainDocumentPart!;
        var paragraph = Assert.Single(main.Document!.Body!.Elements<Paragraph>());
        var hyperlink = Assert.IsType<Hyperlink>(paragraph.ChildElements[0]);
        var relationship = Assert.Single(main.HyperlinkRelationships);
        Assert.Equal(relationship.Id, hyperlink.Id!.Value);
        Assert.Equal(new Uri(url), relationship.Uri);
        Assert.True(relationship.IsExternal);

        var run = Assert.Single(hyperlink.Elements<Run>());
        Assert.NotNull(run.RunProperties!.Bold);
        Assert.NotNull(run.RunProperties.Italic);
        Assert.Equal("Consolas", run.RunProperties.RunFonts!.Ascii!.Value);
        Assert.Equal("Hyperlink", run.RunProperties.RunStyle!.Val!.Value);
        var text = Assert.Single(run.Elements<Text>());
        Assert.Equal(" Example ", text.Text);
        Assert.Equal(SpaceProcessingModeValues.Preserve, text.Space!.Value);
        Assert.Single(Assert.IsType<Run>(paragraph.ChildElements[1]).Elements<Break>());
        Assert.Equal("Next line", paragraph.ChildElements[2].InnerText);
    }

    [Fact]
    public void Write_KeepsCodeIndentationAndBlankLines()
    {
        using var document = Write(new(), new CodeBlockElement { Code = "first\r\n\r\n    third" });

        var run = Assert.Single(document.MainDocumentPart!.Document!.Body!.Descendants<Run>());
        Assert.Equal("Code", run.RunProperties!.RunStyle!.Val!.Value);
        Assert.Collection(run.ChildElements.Skip(1),
            element => Assert.Equal("first", Assert.IsType<Text>(element).Text),
            element => Assert.IsType<Break>(element),
            element => Assert.Equal(string.Empty, Assert.IsType<Text>(element).Text),
            element => Assert.IsType<Break>(element),
            element =>
            {
                var lastLine = Assert.IsType<Text>(element);
                Assert.Equal("    third", lastLine.Text);
                Assert.Equal(SpaceProcessingModeValues.Preserve, lastLine.Space!.Value);
            });
    }

    [Fact]
    public void Write_AppliesQuoteAndAlertFormatting()
    {
        var options = new WordProcessorStylingOptions { BlockQuoteLeftMargin = 900 };
        using var document = Write(options,
            new BlockQuoteElement { Elements = [ParagraphWithText("Quotation")] },
            new BlockQuoteElement { Kind = AlertKind.Warning, Elements = [ParagraphWithText("Alert body")] },
            new HorizontalRuleElement());

        var paragraphs = document.MainDocumentPart!.Document!.Body!.Elements<Paragraph>().ToArray();
        Assert.Equal(new[] { "Quotation", "Warning", "Alert body", "" }, paragraphs.Select(p => p.InnerText));
        Assert.Equal("900", paragraphs[0].ParagraphProperties!.Indentation!.Left!.Value);
        Assert.Single(paragraphs[1].Descendants<Bold>());
        foreach (var paragraph in paragraphs[1..3])
        {
            var properties = paragraph.ParagraphProperties!;
            Assert.Equal("900", properties.Indentation!.Left!.Value);
            Assert.Equal(options.AlertColors.Warning.Background, properties.Shading!.Fill!.Value);
            Assert.Equal(options.AlertColors.Warning.Border, properties.ParagraphBorders!.LeftBorder!.Color!.Value);
        }

        Assert.Equal(BorderValues.Single, paragraphs[3].ParagraphProperties!.ParagraphBorders!.BottomBorder!.Val!.Value);
    }

    [Fact]
    public void Write_UsesSeparateNumberingInstancesAndDefinesAllOrderedLevels()
    {
        var nested = OrderedList(new ListItemElement { Runs = [TextRun("Child")] });
        var parent = OrderedList(
            new ListItemElement { Runs = [TextRun("Parent")], NestedElements = [nested] },
            new ListItemElement { Runs = [TextRun("Sibling")] });
        using var document = Write(new(), parent,
            OrderedList(new ListItemElement { Runs = [TextRun("Restart")] }));

        var main = document.MainDocumentPart!;
        var paragraphs = main.Document!.Body!.Elements<Paragraph>().ToArray();
        Assert.Equal(new[] { "Parent", "Child", "Sibling", "Restart" }, paragraphs.Select(p => p.InnerText));

        var numbering = main.NumberingDefinitionsPart!.Numbering!;
        var references = paragraphs.Select(p => p.ParagraphProperties!.NumberingProperties!).ToArray();
        Assert.Equal(new[] { 0, 1, 0, 0 }, references.Select(reference => reference.NumberingLevelReference!.Val!.Value));
        var ids = references.Select(reference => reference.NumberingId!.Val!.Value).ToArray();
        Assert.Equal(ids[0], ids[2]);
        Assert.Equal(3, ids.Distinct().Count());

        var instances = numbering.Elements<NumberingInstance>().ToDictionary(instance => instance.NumberID!.Value);
        var definitions = numbering.Elements<AbstractNum>().ToDictionary(definition => definition.AbstractNumberId!.Value);
        foreach (int id in ids.Distinct())
        {
            var levels = definitions[instances[id].AbstractNumId!.Val!.Value].Elements<Level>().ToArray();
            Assert.Equal(9, levels.Length);
            for (int index = 0; index < levels.Length; index++)
            {
                Assert.Equal(index, levels[index].LevelIndex!.Value);
                Assert.Equal(NumberFormatValues.Decimal, levels[index].NumberingFormat!.Val!.Value);
                Assert.Equal(1, levels[index].StartNumberingValue!.Val!.Value);
                Assert.Equal($"%{index + 1}.", levels[index].LevelText!.Val!.Value);
            }
        }
    }

    [Theory]
    [InlineData(true, "\u2611")]
    [InlineData(false, "\u2610")]
    public void Write_TaskItemUsesCheckboxAndConfiguredIndentation(bool isChecked, string glyph)
    {
        using var document = Write(new() { ListIndentLeftMargin = 600, ListIndentHangingMargin = 300 },
            new ListElement
            {
                Type = ListType.Bulleted,
                Items = [new ListItemElement { IsChecked = isChecked, Runs = [TextRun("Task")] }]
            });

        var paragraph = Assert.Single(document.MainDocumentPart!.Document!.Body!.Elements<Paragraph>());
        Assert.Collection(paragraph.Elements<Run>(),
            checkbox => Assert.Equal(glyph, checkbox.InnerText),
            label => Assert.Equal("Task", label.InnerText));
        var properties = paragraph.ParagraphProperties!;
        Assert.Null(properties.NumberingProperties);
        Assert.Equal("600", properties.Indentation!.Left!.Value);
        Assert.Equal("300", properties.Indentation.Hanging!.Value);
    }

    [Fact]
    public void Write_AppliesTableAlignmentAndFormatsOnlyHeaderCells()
    {
        using var document = Write(new(), new TableElement
        {
            ColumnAlignments = [TableColumnAlignment.Left, TableColumnAlignment.Center, TableColumnAlignment.Right],
            Rows =
            [
                new TableRowElement
                {
                    IsHeader = true,
                    Cells = [ParagraphWithText("Left"), ParagraphWithText("Center"), ParagraphWithText("Right")]
                },
                new TableRowElement
                {
                    Cells = [ParagraphWithText("A"), ParagraphWithText("B"), ParagraphWithText("C")]
                }
            ]
        });

        var table = Assert.Single(document.MainDocumentPart!.Document!.Body!.Elements<Table>());
        Assert.Equal(3, table.GetFirstChild<TableGrid>()!.Elements<GridColumn>().Count());

        var rows = table.Elements<TableRow>().ToArray();
        Assert.Equal(2, rows.Length);
        var expected = new[] { JustificationValues.Left, JustificationValues.Center, JustificationValues.Right };
        foreach (var row in rows)
        {
            Assert.Equal(expected, row.Elements<TableCell>().Select(cell =>
                cell.GetFirstChild<Paragraph>()!.ParagraphProperties!.Justification!.Val!.Value));
        }

        Assert.All(rows[0].Elements<TableCell>(), cell =>
        {
            Assert.Equal("C0C0C0", cell.TableCellProperties!.Shading!.Fill!.Value);
            Assert.Single(cell.Descendants<Bold>());
        });
        Assert.All(rows[1].Elements<TableCell>(), cell =>
        {
            Assert.Null(cell.TableCellProperties?.Shading);
            Assert.Empty(cell.Descendants<Bold>());
        });
    }

    private static WordprocessingDocument Write(WordProcessorStylingOptions options, params MarkdownElement[] elements)
    {
        var writer = new Writer(Options.Create(options));
        var bytes = writer.Write(new DocumentModel { Elements = [.. elements] });
        return WordprocessingDocument.Open(new MemoryStream(bytes), false);
    }

    private static InlineElement TextRun(string content) => new() { Style = InlineStyle.Text, Content = content };

    private static InlineElement Wrap(InlineStyle style, InlineElement child, string? url = null) =>
        new() { Style = style, Children = [child], Url = url };

    private static ParagraphElement ParagraphWithText(string content) => new() { Runs = [TextRun(content)] };

    private static ListElement OrderedList(params ListItemElement[] items) => new() { Type = ListType.Numbered, Items = items };
}
