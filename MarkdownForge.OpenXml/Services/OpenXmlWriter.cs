using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using MarkdownForge.Core.Interfaces;
using MarkdownForge.Core.Models;
using MarkdownForge.Core.Options;
using Microsoft.Extensions.Options;

namespace MarkdownForge.OpenXml.Services
{
    public sealed class OpenXmlWriter : IDocumentWriter
    {
        private readonly WordProcessorStylingOptions _stylingOptions;
        private MainDocumentPart? _mainDocumentPart;
        private int _nextNumberId;
        private const int NumberingLevelCount = 9;
        private static readonly string[] BulletGlyphs = new string[] { "•", "◦", "▪", "▫" };

        private readonly record struct RunFormatting(
            bool Bold = false,
            bool Italic = false,
            bool Strikethrough = false,
            bool Subscript = false,
            bool Superscript = false,
            bool Inserted = false,
            bool Marked = false
        );

        public byte[] Write(DocumentModel document)
        {
            using var memoryStream = new MemoryStream();

            using (var wordDocument = WordprocessingDocument.Create(memoryStream, WordprocessingDocumentType.Document))
            {
                var mainPart = wordDocument.AddMainDocumentPart();
                _mainDocumentPart = mainPart;
                mainPart.Document = new DocumentFormat.OpenXml.Wordprocessing.Document();
                var body = mainPart.Document.AppendChild(new DocumentFormat.OpenXml.Wordprocessing.Body());
                _nextNumberId = 1;

                EnsureStyle();

                foreach (MarkdownElement element in document.Elements)
                {
                    // Process each element
                    var openXmlElement = ConvertElementToOpenXml(element);
                    foreach (var item in openXmlElement)
                    {
                        body.Append(item);
                    }
                }

                mainPart.Document.Save();
            }

            return memoryStream.ToArray();
        }

        private AbstractNum BuildAbstractNumber(int abstractNumberId, ListType listType)
        {
            var abstractNumber = new AbstractNum { AbstractNumberId = abstractNumberId };

            for (int levelIndex = 0; levelIndex < NumberingLevelCount; levelIndex++)
            {
                var indentLeft = (_stylingOptions.ListIndentLeftMargin * (levelIndex + 1)).ToString();
                var level = listType == ListType.Bulleted ?
                    new Level(new NumberingFormat { Val = NumberFormatValues.Bullet },
                    new LevelText { Val = BulletGlyphs[levelIndex % BulletGlyphs.Length] },
                    new PreviousParagraphProperties(new Indentation { Left = indentLeft, Hanging = _stylingOptions.ListIndentHangingMargin.ToString() })) :
                    new Level(new StartNumberingValue { Val = 1 },
                    new NumberingFormat { Val = NumberFormatValues.Decimal },
                    new LevelText { Val = $"%{levelIndex + 1}." },
                    new PreviousParagraphProperties(new Indentation { Left = indentLeft, Hanging = _stylingOptions.ListIndentHangingMargin.ToString() }));
                level.LevelIndex = levelIndex;

                abstractNumber.Append(level);
            }

            return abstractNumber;
        }

        private static Run BuildCheckBoxRun(bool isChecked)
        {
            return new Run(new Text((isChecked ? "\u2611" : "\u2610") + " ")
            {
                Space = SpaceProcessingModeValues.Preserve
            });
        }

        private OpenXmlElement BuildLeafRun(InlineElement element, RunFormatting formatting, string? url)
        {
            var run = new Run(new Text(element.Content ?? string.Empty) { Space = SpaceProcessingModeValues.Preserve });
            var runProperties = new RunProperties();

            Uri? uri = null;

            if (url != null)
            {
                Uri.TryCreate(url, UriKind.RelativeOrAbsolute, out uri);

            }

            if (formatting.Bold)
            {
                runProperties.Append(new Bold());

            }

            if (formatting.Italic)
            {
                runProperties.Append(new Italic());

            }

            if (formatting.Strikethrough)
            {
                runProperties.Append(new Strike());

            }

            if (formatting.Subscript)
            {
                runProperties.Append(new VerticalTextAlignment { Val = VerticalPositionValues.Subscript });

            }

            if (formatting.Superscript)
            {
                runProperties.Append(new VerticalTextAlignment { Val = VerticalPositionValues.Superscript });

            }

            if (formatting.Inserted)
            {
                runProperties.Append(new Underline { Val = UnderlineValues.Single });

            }

            if (formatting.Marked)
            {
                runProperties.Append(new Highlight { Val = HighlightColorValues.Yellow });

            }

            if (element.Style == InlineStyle.Code)
            {
                // Do not use the Code style here. Runs cannot have more than one style applied.
                // Because of that, we will defer to the Hyperlink style over the code style.
                runProperties.Append(new RunFonts { Ascii = _stylingOptions.CodeFontFamily });

            }

            if (uri != null)
            {
                runProperties.Append(new RunStyle { Val = "Hyperlink" });

            }

            if (runProperties.HasChildren)
            {
                run.RunProperties = runProperties;

            }

            if (uri != null)
            {
                var relationship = _mainDocumentPart!.AddHyperlinkRelationship(uri, true);
                return new Hyperlink(run) { Id = relationship.Id };

            }

            return run;
        }

        private IEnumerable<OpenXmlElement> BuildRuns(IEnumerable<InlineElement>? elements, RunFormatting formatting = default, string? linkUrl = null)
        {
            if (elements == null)
            {
                return Array.Empty<OpenXmlElement>();

            }

            var results = new List<OpenXmlElement>();

            foreach (var element in elements)
            {
                switch (element.Style)
                {
                    case InlineStyle.Bold:
                        results.AddRange(BuildRuns(element.Children, formatting with { Bold = true }, linkUrl));
                        break;
                    case InlineStyle.Italic:
                        results.AddRange(BuildRuns(element.Children, formatting with { Italic = true }, linkUrl));
                        break;
                    case InlineStyle.Strikethrough:
                        results.AddRange(BuildRuns(element.Children, formatting with { Strikethrough = true }, linkUrl));
                        break;
                    case InlineStyle.Subscript:
                        results.AddRange(BuildRuns(element.Children, formatting with { Subscript = true }, linkUrl));
                        break;
                    case InlineStyle.Superscript:
                        results.AddRange(BuildRuns(element.Children, formatting with { Superscript = true }, linkUrl));
                        break;
                    case InlineStyle.Inserted:
                        results.AddRange(BuildRuns(element.Children, formatting with { Inserted = true }, linkUrl));
                        break;
                    case InlineStyle.Marked:
                        results.AddRange(BuildRuns(element.Children, formatting with { Marked = true }, linkUrl));
                        break;
                    case InlineStyle.Hyperlink:
                        results.AddRange(BuildRuns(element.Children, formatting, element.Url));
                        break;
                    case InlineStyle.LineBreak:
                        results.Add(new Run(new Break()));
                        break;
                    default:
                        results.Add(BuildLeafRun(element, formatting, linkUrl));
                        break;
                }
            }

            return results;
        }

        private IEnumerable<OpenXmlElement> ConvertElementToOpenXml(MarkdownElement element)
        {
            switch (element)
            {
                case BlockQuoteElement blockquote:
                    return ConvertBlockquoteToOpenXml(blockquote);
                case CodeBlockElement codeBlock:
                    return ConvertCodeBlockToOpenXml(codeBlock);
                case HeadingElement heading:
                    return ConvertHeadingToOpenXml(heading);
                case HorizontalRuleElement horizontalRule:
                    return ConvertHorizontalRuleToOpenXml();
                case ImageElement image:
                    return ConvertImageToOpenXml(image);
                case ListElement list:
                    return ConvertListToOpenXml(list);
                case ParagraphElement paragraph:
                    return ConvertParagraphToOpenXml(paragraph);
                case TableElement table:
                    return ConvertTableToOpenXml(table);
            }

            return Enumerable.Empty<OpenXmlElement>();
        }

        private IEnumerable<OpenXmlElement> ConvertBlockquoteToOpenXml(BlockQuoteElement blockquote)
        {
            var elements = blockquote.Elements;
            var kind = blockquote.Kind;

            var converted = elements.SelectMany(ConvertElementToOpenXml).ToList();

            if (kind.HasValue)
            {
                var label = new Paragraph(
                    new Run(
                        new RunProperties(new Bold()),
                        new Text(kind.Value.ToString())));
                converted.Insert(0, label);

            }

            foreach (var child in converted)
            {
                if (child is Paragraph paragraph)
                {
                    paragraph.ParagraphProperties ??= new ParagraphProperties();
                    paragraph.ParagraphProperties.Indentation = new Indentation { Left = _stylingOptions.BlockQuoteLeftMargin.ToString() };

                    if (kind.HasValue)
                    {
                        var color = GetAlertColor(kind.Value);
                        paragraph.ParagraphProperties.Shading = new Shading { Val = ShadingPatternValues.Clear, Color = "auto", Fill = color.Background };
                        paragraph.ParagraphProperties.ParagraphBorders = new ParagraphBorders(new LeftBorder { Val = BorderValues.Single, Size = 24, Color = color.Border });

                    }

                }
            }

            return converted;
        }

        private IEnumerable<OpenXmlElement> ConvertCodeBlockToOpenXml(CodeBlockElement codeBlock)
        {
            string code = codeBlock.Code;

            var run = new Run();
            run.RunProperties = new RunProperties(new RunStyle { Val = "Code" });

            var lines = code.Replace("\r\n", "\n").Split('\n');
            for (int line = 0; line < lines.Length; line++)
            {
                run.AppendChild(new Text(lines[line]) { Space = SpaceProcessingModeValues.Preserve });
                if (line < lines.Length - 1)
                {
                    run.AppendChild(new Break());

                }

            }

            var paragraph = new Paragraph(run);

            return new[] { paragraph };

        }

        private IEnumerable<OpenXmlElement> ConvertHeadingToOpenXml(HeadingElement heading)
        {
            List<InlineElement> runs = heading.Runs;
            int level = heading.Level;

            var newHeading = new Paragraph(
                new ParagraphProperties(new ParagraphStyleId { Val = $"Heading{level}" })
                );
            newHeading.Append(BuildRuns(runs));

            return new[] { newHeading };
        }

        private AlertColor GetAlertColor(AlertKind value)
        {
            switch (value)
            {
                case AlertKind.Note:
                    return _stylingOptions.AlertColors.Note;
                case AlertKind.Tip:
                    return _stylingOptions.AlertColors.Tip;
                case AlertKind.Warning:
                    return _stylingOptions.AlertColors.Warning;
                case AlertKind.Important:
                    return _stylingOptions.AlertColors.Important;
                case AlertKind.Caution:
                    return _stylingOptions.AlertColors.Caution;
                default:
                    throw new ArgumentOutOfRangeException(nameof(value));
            }
        }

        private IEnumerable<OpenXmlElement> ConvertHorizontalRuleToOpenXml()
        {
            var hRule = new Paragraph(new ParagraphProperties(new ParagraphBorders(new BottomBorder { Val = BorderValues.Single, Size = 6, Space = 1, Color = "auto" })));

            return new[] { hRule };
        }

        private IEnumerable<OpenXmlElement> ConvertImageToOpenXml(ImageElement image)
        {
            // This is only a stub
            return Enumerable.Empty<OpenXmlElement>();
        }

        private IEnumerable<OpenXmlElement> ConvertListToOpenXml(ListElement listElement, int indentLevel = 0)
        {
            IEnumerable<ListItemElement> listItems = listElement.Items;
            ListType listType = listElement.Type;
            int numberingLevel = Math.Min(indentLevel, NumberingLevelCount - 1);

            if (_mainDocumentPart == null)
            {
                throw new InvalidOperationException("MainDocumentPart is not initialized.");

            }

            var numberingPart = _mainDocumentPart.NumberingDefinitionsPart ?? _mainDocumentPart.AddNewPart<NumberingDefinitionsPart>();

            if (numberingPart.Numbering == null)
            {
                numberingPart.Numbering = new Numbering();
                AbstractNum abstractNumBulleted = BuildAbstractNumber(0, ListType.Bulleted);
                AbstractNum abstractNumNumbered = BuildAbstractNumber(1, ListType.Numbered);

                numberingPart.Numbering.Append(abstractNumBulleted);
                numberingPart.Numbering.Append(abstractNumNumbered);

            }

            int abstractNumberId = listType == ListType.Bulleted ? 0 : 1;

            var num = new NumberingInstance(new AbstractNumId { Val = abstractNumberId })
            {
                NumberID = _nextNumberId
            };

            int numberId = _nextNumberId;
            _nextNumberId++;

            numberingPart.Numbering.Append(num);

            var results = new List<OpenXmlElement>();

            foreach (var item in listItems)
            {
                Paragraph paragraph;

                if (item.IsChecked.HasValue)
                {
                    var indentLeft = (_stylingOptions.ListIndentLeftMargin * (numberingLevel + 1)).ToString();
                    paragraph = new Paragraph(
                        new ParagraphProperties(
                            new ParagraphStyleId { Val = "ListParagraph" }, 
                            new Indentation { Left = indentLeft, Hanging = _stylingOptions.ListIndentHangingMargin.ToString() }));

                    paragraph.Append(BuildCheckBoxRun(item.IsChecked.Value));

                }
                else
                {
                    paragraph = new Paragraph(
                        new ParagraphProperties(
                            new ParagraphStyleId { Val = "ListParagraph" },
                            new NumberingProperties(
                                new NumberingLevelReference { Val = numberingLevel },
                                new NumberingId { Val = numberId })));

                }

                paragraph.Append(BuildRuns(item.Runs));

                results.Add(paragraph);

                foreach (var child in item.NestedElements)
                {
                    if (child is ListElement childList)
                    {
                        results.AddRange(ConvertListToOpenXml(childList, indentLevel + 1));

                    }
                    else
                    {
                        results.AddRange(ConvertElementToOpenXml(child));

                    }

                }
            }

            return results;
        }

        private IEnumerable<OpenXmlElement> ConvertParagraphToOpenXml(ParagraphElement paragraphElement, JustificationValues? alignment = null)
        {
            var paragraph = new Paragraph(BuildRuns(paragraphElement.Runs));

            if (alignment is { } value)
            {
                paragraph.ParagraphProperties ??= new ParagraphProperties();
                paragraph.ParagraphProperties.Justification = new Justification { Val = value };

            }

            return new[] { paragraph };
        }

        private IEnumerable<OpenXmlElement> ConvertTableToOpenXml(TableElement tableElement)
        {
            IEnumerable<TableRowElement> rows = tableElement.Rows;
            List<TableColumnAlignment> columnAlignments = tableElement.ColumnAlignments;

            var tableProperties = new TableProperties(new TableBorders(
                new TopBorder { Val = BorderValues.Single, Size = 4 },
                new LeftBorder { Val = BorderValues.Single, Size = 4 },
                new BottomBorder { Val = BorderValues.Single, Size = 4 },
                new RightBorder { Val = BorderValues.Single, Size = 4 },
                new InsideVerticalBorder { Val = BorderValues.Single, Size = 4 }));

            var table = new Table(tableProperties);

            int columnCount = columnAlignments.Count > 0 ? columnAlignments.Count : (rows.FirstOrDefault()?.Cells.Count ?? 0);
            var tableGrid = new TableGrid();
            for (int columnIndex = 0; columnIndex < columnCount; columnIndex++)
            {
                tableGrid.Append(new GridColumn());
            }

            table.Append(tableGrid);

            foreach (var row in rows)
            {
                var tableRow = new TableRow();

                for (int columnIndex = 0; columnIndex < columnCount; columnIndex++)
                {
                    var cell = row.Cells[columnIndex];

                    JustificationValues? alignment = null;

                    if (columnIndex < columnAlignments.Count)
                    {
                        switch (columnAlignments[columnIndex])
                        {
                            case TableColumnAlignment.Left:
                                alignment = JustificationValues.Left;
                                break;
                            case TableColumnAlignment.Center:
                                alignment = JustificationValues.Center;
                                break;
                            case TableColumnAlignment.Right:
                                alignment = JustificationValues.Right;
                                break;
                        }

                    }

                    var newCell = columnIndex < row.Cells.Count
                        ? new TableCell(ConvertParagraphToOpenXml(row.Cells[columnIndex], alignment))
                        : new TableCell(new Paragraph());

                    if (row.IsHeader)
                    {
                        newCell.PrependChild(new TableCellProperties(new Shading
                        {
                            Val = ShadingPatternValues.Clear,
                            Fill = "C0C0C0"
                        }));

                        foreach (var run in newCell.Descendants<Run>())
                        {
                            run.RunProperties ??= new RunProperties();
                            run.RunProperties.Bold = new Bold();
                        }

                    }

                    tableRow.AppendChild(newCell);
                }

                table.AppendChild(tableRow);
            }

            return new[] { table };
        }

        private void EnsureStyle()
        {
            if (_mainDocumentPart == null)
            {
                throw new InvalidOperationException("MainDocumentPart is not initialized.");

            }

            var styleParts = _mainDocumentPart.StyleDefinitionsPart ?? _mainDocumentPart.AddNewPart<StyleDefinitionsPart>();

            if (styleParts.Styles == null)
            {
                styleParts.Styles = new Styles();

                var normalStyle = new Style(new StyleName { Val = "Normal" }, new StyleRunProperties(new RunFonts { Ascii = _stylingOptions.BodyFontFamily }))
                {
                    Type = StyleValues.Paragraph,
                    StyleId = "Normal",
                    Default = true
                };
                styleParts.Styles.Append(normalStyle);

                var codeStyle = new Style(new StyleName { Val = "Code" }, new BasedOn { Val = "Normal" }, new StyleRunProperties(new RunFonts { Ascii = _stylingOptions.CodeFontFamily }))
                {
                    Type = StyleValues.Character,
                    StyleId = "Code"
                };
                styleParts.Styles.Append(codeStyle);

                var headingSizes = new Dictionary<int, int> { { 1, _stylingOptions.Heading1FontSize }, 
                    { 2, _stylingOptions.Heading2FontSize }, 
                    { 3, _stylingOptions.Heading3FontSize }, 
                    { 4, _stylingOptions.Heading4FontSize }, 
                    { 5, _stylingOptions.Heading5FontSize }, 
                    { 6, _stylingOptions.Heading6FontSize } };

                foreach (var (level, size) in headingSizes)
                {
                    var fontSize = new FontSize
                    {
                        Val = (size * 2).ToString(System.Globalization.CultureInfo.InvariantCulture)
                    };

                    var headingStyle = new Style(new StyleName { Val = $"heading {level}" }, new BasedOn { Val = "Normal" }, new NextParagraphStyle { Val = "Normal" }, new StyleRunProperties(new Bold(), fontSize))
                    {
                        Type = StyleValues.Paragraph,
                        StyleId = $"Heading{level}"
                    };

                    styleParts.Styles.Append(headingStyle);
                }

                var listParagraphStyle = new Style(new StyleName { Val = "List Paragraph" }, new BasedOn { Val = "Normal" }, new StyleParagraphProperties(new Indentation { Left = _stylingOptions.ListIndentLeftMargin.ToString(), Hanging = _stylingOptions.ListIndentHangingMargin.ToString() }))
                {
                    Type = StyleValues.Paragraph,
                    StyleId = "ListParagraph"
                };
                styleParts.Styles.Append(listParagraphStyle);

                var hyperLinkStyle = new Style(new StyleName { Val = "Hyperlink" }, new StyleRunProperties(new Color { Val = _stylingOptions.HyperlinkColor }, new Underline { Val = UnderlineValues.Single }))
                {
                    Type = StyleValues.Character,
                    StyleId = "Hyperlink"
                };
                styleParts.Styles.Append(hyperLinkStyle);
            }
        }

        public OpenXmlWriter(IOptions<WordProcessorStylingOptions> options)
        {
            _stylingOptions = options.Value;
        }
    }
}
