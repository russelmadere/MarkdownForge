using Markdig;
using MarkdownForge.Core.Interfaces;
using MarkdownForge.Core.Models;

namespace MarkdownForge.Markdown.Services
{
    public sealed class MarkdigParser : IMarkdownParser
    {
        public DocumentModel Parse(string markdown)
        {
            if (markdown is null)
            {
                throw new ArgumentNullException("Markdown content cannot be null.", nameof(markdown));

            }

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



            }
            // Implementation for parsing markdown

            return results;
        }

        private static MarkdownElement? ConvertBlock(Markdig.Syntax.Block block)
        {
            switch (block)
            {
                case Markdig.Syntax.ParagraphBlock paragraphBlock:
                    return new ParagraphElement
                    {
                        Runs = ConvertInlineBlock(paragraphBlock.Inline)
                    };
                // Handle other block types as needed
                default:
                    throw new NotSupportedException($"Block type '{block.GetType().Name}' is not supported.");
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
    }
}
