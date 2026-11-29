using MarkdownForge.Core.Exceptions;
using MarkdownForge.Core.Interfaces;
using MarkdownForge.Core.Options;
using MarkdownForge.Infrastructure.Services;
using MarkdownForge.Markdown.Services;
using MarkdownForge.OpenXml.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings
{
    Args = args,
    ContentRootPath = AppContext.BaseDirectory
});

if (args.Length != 2)
{
    Console.WriteLine("Usage: MarkdownForge <input.md> <output.docx>.");
    Environment.Exit(1);
    return;

}

var markdownFile = args[0];
var outputFile = args[1];

builder.Services.Configure<WordProcessorStylingOptions>(builder.Configuration.GetSection("WordProcessorStyling"));

builder.Services.AddSingleton<IMarkdownParser, MarkdigParser>();
builder.Services.AddSingleton<IDocumentWriter, OpenXmlWriter>();
builder.Services.AddSingleton<IDocumentConverter, MarkdownConverter>();
builder.Services.AddSingleton<IFileReader, FileReader>();
builder.Services.AddSingleton<IFileWriter, FileWriter>();

var host = builder.Build();

var converter = host.Services.GetRequiredService<IDocumentConverter>();
var logger = host.Services.GetRequiredService<ILogger<Program>>();

try
{
    await converter.Convert(markdownFile, outputFile);

}
catch (ConversionException ex)
{
    logger.LogError(ex, "Conversion failed: {Message}", ex.Message);
    Console.WriteLine("Conversion failes: {ex.MEssage}");
    Environment.Exit(1);

}