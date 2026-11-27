namespace MarkdownForge.Core.Exceptions
{
    public sealed class ConversionException : Exception
    {
        public ConversionException(string? message, Exception? innerException) : base(message, innerException)
        { }

        public ConversionException(string? message) : base(message)
        { }

        public ConversionException()
        { }
    }
}
