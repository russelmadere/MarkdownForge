namespace MarkdownForge.Core.Options
{
    public sealed class AlertColorOptions
    {
        public AlertColor Note { get; init; } = new AlertColor();
        public AlertColor Warning { get; init; } = new AlertColor();
        public AlertColor Tip { get; init; } = new AlertColor();
        public AlertColor Important { get; init; } = new AlertColor();
        public AlertColor Caution { get; init; } = new AlertColor();
    }
}
