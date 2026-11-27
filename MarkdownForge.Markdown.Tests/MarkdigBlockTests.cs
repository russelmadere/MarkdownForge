using MarkdownForge.Core.Models;
using MarkdownForge.Markdown.Services;

namespace MarkdownForge.Markdown.Tests;

public class MarkdigBlockTests
{
    private readonly MarkdigParser _parser = new();

    [Fact]
    public void Parse_PreservesBlockOrderAndCodeLanguage()
    {
        var document = _parser.Parse("""
            ## Setup

            Start here.

            ---

            ```csharp
            var count = 1;
            ```
            """);

        Assert.Collection(document.Elements,
            element =>
            {
                var heading = Assert.IsType<HeadingElement>(element);
                Assert.Equal(2, heading.Level);
                Assert.Equal("Setup", Assert.Single(heading.Runs).Content);
            },
            element => Assert.Equal("Start here.", Assert.Single(Assert.IsType<ParagraphElement>(element).Runs).Content),
            element => Assert.IsType<HorizontalRuleElement>(element),
            element =>
            {
                var code = Assert.IsType<CodeBlockElement>(element);
                Assert.Equal("csharp", code.Language);
                Assert.Equal("var count = 1;", code.Code);
            });
    }

    [Fact]
    public void Parse_PreservesNestedListsAndTaskState()
    {
        var document = _parser.Parse("""
            1. Parent
               - [x] Done
               - [ ] Pending
               - Plain
            """);

        var outer = Assert.IsType<ListElement>(Assert.Single(document.Elements));
        Assert.Equal(ListType.Numbered, outer.Type);
        var parent = Assert.Single(outer.Items);
        Assert.Equal("Parent", Assert.Single(parent.Runs).Content);
        var nested = Assert.IsType<ListElement>(Assert.Single(parent.NestedElements));
        Assert.Equal(ListType.Bulleted, nested.Type);
        Assert.Collection(nested.Items,
            item => AssertTask(item, true, "Done"),
            item => AssertTask(item, false, "Pending"),
            item => AssertTask(item, null, "Plain"));
    }

    [Theory]
    [InlineData("> Ordinary quote", null, "Ordinary quote")]
    [InlineData("> [!NOTE]\n> Read this", AlertKind.Note, "Read this")]
    [InlineData("> [!TIP]\n> Read this", AlertKind.Tip, "Read this")]
    [InlineData("> [!IMPORTANT]\n> Read this", AlertKind.Important, "Read this")]
    [InlineData("> [!WARNING]\n> Read this", AlertKind.Warning, "Read this")]
    [InlineData("> [!CAUTION]\n> Read this", AlertKind.Caution, "Read this")]
    public void Parse_PreservesQuoteContentAndAlertKind(string markdown, AlertKind? kind, string content)
    {
        var quote = Assert.IsType<BlockQuoteElement>(Assert.Single(_parser.Parse(markdown).Elements));

        Assert.Equal(kind, quote.Kind);
        var paragraph = Assert.IsType<ParagraphElement>(Assert.Single(quote.Elements));
        Assert.Equal(content, Assert.Single(paragraph.Runs).Content);
    }

    [Fact]
    public void Parse_PreservesTableAlignmentHeaderAndCellContent()
    {
        var document = _parser.Parse("""
            | Item | Status | Count |
            | :--- | :----: | ----: |
            | Bolt | **OK** | 4     |
            """);

        var table = Assert.IsType<TableElement>(Assert.Single(document.Elements));
        Assert.Equal(new[] { TableColumnAlignment.Left, TableColumnAlignment.Center, TableColumnAlignment.Right },
            table.ColumnAlignments);
        Assert.Collection(table.Rows,
            header =>
            {
                Assert.True(header.IsHeader);
                Assert.Equal(new[] { "Item", "Status", "Count" },
                    header.Cells.Select(cell => Assert.Single(cell.Runs).Content));
            },
            row =>
            {
                Assert.False(row.IsHeader);
                Assert.Collection(row.Cells,
                    cell => Assert.Equal("Bolt", Assert.Single(cell.Runs).Content),
                    cell =>
                    {
                        var bold = Assert.Single(cell.Runs, run => run.Style != InlineStyle.Text || !string.IsNullOrEmpty(run.Content));
                        Assert.Equal(InlineStyle.Bold, bold.Style);
                        Assert.Equal("OK", Assert.Single(bold.Children!).Content);
                    },
                    cell => Assert.Equal("4", Assert.Single(cell.Runs).Content));
            });
    }

    private static void AssertTask(ListItemElement item, bool? isChecked, string text)
    {
        Assert.Equal(isChecked, item.IsChecked);
        Assert.Equal(text, string.Concat(item.Runs.Select(run => run.Content)).TrimStart());
    }
}
