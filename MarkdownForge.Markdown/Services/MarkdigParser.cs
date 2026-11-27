using Markdig;
using MarkdownForge.Core.Interfaces;
using MarkdownForge.Core.Models;

namespace MarkdownForge.Markdown.Services
{
    public sealed class MarkdigParser : IMarkdownParser
    {
        public DocumentModel Parse(string markdown)
        {
            ArgumentNullException.ThrowIfNull(markdown);

            DocumentModel results = new DocumentModel();

            var pipeline = new Markdig.MarkdownPipelineBuilder()
                .UseAutoLinks()
                .UsePipeTables()
                .UseEmphasisExtras()
                .UseTaskLists()
                .UseAlertBlocks()
                .Build();

            var markdownDocument = Markdig.Markdown.Parse(markdown, pipeline);

            foreach (var block in markdownDocument)
            {

                var element = ConvertBlock(block);

                if (element is not null)
                {
                    results.Elements.Add(element);

                }

            }

            return results;
        }

        private static MarkdownElement? ConvertBlock(Markdig.Syntax.Block block)
        {
            switch (block)
            {
                case Markdig.Syntax.CodeBlock codeBlock:
                    return new CodeBlockElement
                    {
                        Language = (codeBlock as Markdig.Syntax.FencedCodeBlock)?.Info,
                        Code = codeBlock.Lines.ToString()
                    };
                case Markdig.Syntax.HeadingBlock headingBlock:
                    return new HeadingElement
                    {
                        Level = headingBlock.Level,
                        Runs = ConvertInlineBlock(headingBlock.Inline)
                    };
                case Markdig.Syntax.ListBlock listBlock:
                    var listItems = new List<ListItemElement>();
                    foreach (var listItem in listBlock)
                    {
                        if (listItem is Markdig.Syntax.ListItemBlock listItemBlock)
                        {
                            listItems.Add(ConvertListItem(listItemBlock));

                        }

                    }

                    return new ListElement
                    {
                        Type = listBlock.IsOrdered ? ListType.Numbered : ListType.Bulleted,
                        Items = listItems
                    };
                case Markdig.Syntax.ParagraphBlock paragraphBlock:
                    return new ParagraphElement
                    {
                        Runs = ConvertInlineBlock(paragraphBlock.Inline)
                    };
                case Markdig.Syntax.QuoteBlock quouteBlock:
                    return ConvertQuoteBlock(quouteBlock);
                case Markdig.Extensions.Tables.Table tableBlock:
                    var rows = new List<TableRowElement>();
                    foreach (var row in tableBlock)
                    {
                        if (row is Markdig.Extensions.Tables.TableRow tableRow)
                        {
                            rows.Add(ConvertTableRow(tableRow));

                        }
                    }

                    var columnAlignments = new List<TableColumnAlignment>();
                    columnAlignments = tableBlock.ColumnDefinitions.Select(cd =>
                    {
                        return cd.Alignment switch
                        {
                            Markdig.Extensions.Tables.TableColumnAlign.Center => TableColumnAlignment.Center,
                            Markdig.Extensions.Tables.TableColumnAlign.Right => TableColumnAlignment.Right,
                            _ => TableColumnAlignment.Left
                        };
                    }).ToList();

                    return new TableElement
                    {
                        ColumnAlignments = columnAlignments,
                        Rows = rows
                    };
                case Markdig.Syntax.ThematicBreakBlock thematicBreakBlock:
                    return new HorizontalRuleElement();
                // Handle other block types as needed
                default:
                    return null;
            }

        }

        private static List<InlineElement> ConvertInlineBlock(Markdig.Syntax.Inlines.ContainerInline? inline)
        {
            List<InlineElement> results = new List<InlineElement>();

            if (inline is null)
            {
                return results;

            }

            foreach (var child in inline)
            {
                switch (child)
                {
                    case Markdig.Extensions.TaskLists.TaskList:
                        // Checked State is extracted separately in another function, so we can ignore it here
                        break;
                    case Markdig.Syntax.Inlines.LiteralInline literalInline:
                        results.Add(new InlineElement
                        {
                            Style = InlineStyle.Text,
                            Content = literalInline.Content.ToString()
                        });
                        break;
                    case Markdig.Syntax.Inlines.CodeInline codeInline:
                        results.Add(new InlineElement
                        {
                            Style = InlineStyle.Code,
                            Content = codeInline.Content.ToString()
                        });
                        break;
                    case Markdig.Syntax.Inlines.EmphasisInline emphasisInline:
                        if (emphasisInline.DelimiterCount == 2)
                        {
                            switch (emphasisInline.DelimiterChar)
                            {
                                case '*':
                                case '_':
                                    results.Add(new InlineElement
                                    {
                                        Style = InlineStyle.Bold,
                                        Children = ConvertInlineBlock(emphasisInline)
                                    });
                                    break;
                                case '~':
                                    results.Add(new InlineElement
                                    {
                                        Style = InlineStyle.Strikethrough,
                                        Children = ConvertInlineBlock(emphasisInline)
                                    });
                                    break;
                                case '+':
                                    results.Add(new InlineElement
                                    {
                                        Style = InlineStyle.Inserted,
                                        Children = ConvertInlineBlock(emphasisInline)
                                    });
                                    break;
                                case '=':
                                    results.Add(new InlineElement
                                    {
                                        Style = InlineStyle.Marked,
                                        Children = ConvertInlineBlock(emphasisInline)
                                    });
                                    break;
                                default:
                                    results.AddRange(ConvertInlineBlock(emphasisInline));
                                    break;
                            }
                        }
                        else if (emphasisInline.DelimiterCount == 1)
                        {
                            switch (emphasisInline.DelimiterChar)
                            {
                                case '*':
                                case '_':
                                    results.Add(new InlineElement
                                    {
                                        Style = InlineStyle.Italic,
                                        Children = ConvertInlineBlock(emphasisInline)
                                    });
                                    break;
                                case '~':
                                    results.Add(new InlineElement
                                    {
                                        Style = InlineStyle.Subscript,
                                        Children = ConvertInlineBlock(emphasisInline)
                                    });
                                    break;
                                case '^':
                                    results.Add(new InlineElement
                                    {
                                        Style = InlineStyle.Superscript,
                                        Children = ConvertInlineBlock(emphasisInline)
                                    });
                                    break;
                                default:
                                    results.AddRange(ConvertInlineBlock(emphasisInline));
                                    break;
                            }
                        }
                        else
                        {
                            results.AddRange(ConvertInlineBlock(emphasisInline));
                        }
                        break;
                    case Markdig.Syntax.Inlines.LinkInline linkInline:
                        if (linkInline.IsImage)
                        {
                            break;
                        }

                        results.Add(new InlineElement
                        {
                            Style = InlineStyle.Hyperlink,
                            Url = linkInline.Url,
                            Children = ConvertInlineBlock(linkInline)
                        });

                        break;
                    case Markdig.Syntax.Inlines.AutolinkInline autolinkInline:
                        results.Add(new InlineElement
                        {
                            Style = InlineStyle.Hyperlink,
                            Url = autolinkInline.Url,
                            Children = new List<InlineElement>
                            {
                                new InlineElement
                                {
                                    Style = InlineStyle.Text,
                                    Content = autolinkInline.Url
                                }
                            }
                        });
                        break;
                    case Markdig.Syntax.Inlines.LineBreakInline lineBreakInline:
                        if (lineBreakInline.IsHard)
                        {
                            results.Add(new InlineElement
                            {
                                Style = InlineStyle.LineBreak
                            });
                        }
                        else
                        {
                            results.Add(new InlineElement
                            {
                                Style = InlineStyle.Text,
                                Content = " "
                            });
                        }
                        break;
                    case Markdig.Syntax.Inlines.ContainerInline containerInline:
                        results.AddRange(ConvertInlineBlock(containerInline));
                        break;
                    default:
                        break; // Other inline types will be treated as empty string and ignored for now. We can add support for them later if needed.
                }
            }

            return results;
        }

        private static ListItemElement ConvertListItem(Markdig.Syntax.ListItemBlock listItemBlock)
        {
            var elements = new List<MarkdownElement>();
            List<InlineElement> text = new List<InlineElement>();
            bool foundText = false;
            bool? isChecked = null;

            foreach (var block in listItemBlock)
            {
                if (!foundText && block is Markdig.Syntax.ParagraphBlock paragraphBlock)
                {
                    if (paragraphBlock.Inline?.FirstChild is Markdig.Extensions.TaskLists.TaskList taskList)
                    {
                        isChecked = taskList.Checked;

                    }

                    text = ConvertInlineBlock(paragraphBlock.Inline);
                    foundText = true;
                    continue; // Skip adding the paragraph block to the elements list since we already extracted its text
                }

                var element = ConvertBlock(block);
                if (element is not null)
                {
                    elements.Add(element);

                }

            }

            return new ListItemElement
            {
                Runs = text,
                NestedElements = elements,
                IsChecked = isChecked
            };
        }

        private static BlockQuoteElement ConvertQuoteBlock(Markdig.Syntax.QuoteBlock quoteBlock)
        {
            var elements = new List<MarkdownElement>();
            foreach (var block in quoteBlock)
            {
                var element = ConvertBlock(block);
                if (element is not null)
                {
                    elements.Add(element);

                }

            }

            AlertKind? alertKind = null;
            if (quoteBlock is Markdig.Extensions.Alerts.AlertBlock alertBlock)
            {
                alertKind = alertBlock.Kind.ToString().ToUpperInvariant() switch
                {
                    "NOTE" => AlertKind.Note,
                    "WARNING" => AlertKind.Warning,
                    "TIP" => AlertKind.Tip,
                    "IMPORTANT" => AlertKind.Important,
                    "CAUTION" => AlertKind.Caution,
                    _ => null
                };
            }

            return new BlockQuoteElement
            {
                Elements = elements,
                Kind = alertKind
            };
        }

        private static TableRowElement ConvertTableRow(Markdig.Extensions.Tables.TableRow tableRow)
        {
            var cells = new List<ParagraphElement>();
            foreach (var cell in tableRow)
            {
                if (cell is Markdig.Extensions.Tables.TableCell tableCell)
                {
                    List<InlineElement> cellContent = new List<InlineElement>();
                    foreach (var child in tableCell)
                    {
                        if (child is Markdig.Syntax.ParagraphBlock paragraphBlock)
                        {
                            cellContent = ConvertInlineBlock(paragraphBlock.Inline);
                            break;

                        }

                    }

                    var cellElement = new ParagraphElement
                    {
                        Runs = cellContent
                    };

                    cells.Add(cellElement);

                }

            }

            return new TableRowElement
            {
                Cells = cells,
                IsHeader = tableRow.IsHeader
            };
        }
    }
}
