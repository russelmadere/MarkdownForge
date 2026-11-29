using Microsoft.Extensions.Options;

namespace MarkdownForge.Core.Options
{
    public sealed class WordProcessorStylingOptions
    {
        public string BodyFontFamily { get; init; } = "Calibri";
        public string BodyFontSize { get; init; } = "12pt";
        public string CodeFontFamily { get; init; } = "Consolas";
        public string CodeFontSize { get; init; } = "10pt";
        public string HyperlinkColor { get; init; } = "0563C1";
        public int ListIndentLeftMargin { get; init; } = 720; // 0.5 inch
        public int ListIndentHangingMargin { get; init; } = 360; // 0.25 inch
        public int BlockQuoteLeftMargin { get; init; } = 720; // 0.5 inch
        public int Heading1FontSize { get; init; } = 24;
        public int Heading2FontSize { get; init; } = 20;
        public int Heading3FontSize { get; init; } = 16;
        public int Heading4FontSize { get; init; } = 14;
        public int Heading5FontSize { get; init; } = 12;
        public int Heading6FontSize { get; init; } = 10;
        public AlertColorOptions AlertColors { get; set; } = new AlertColorOptions();
    }
}
