using System.Net;
using MarkdownForge.Core.Exceptions;
using MarkdownForge.Infrastructure.Services;

namespace MarkdownForge.Infrastructure.Tests;

public class ImageReaderTests
{
    [Theory]
    [InlineData("images/logo.png", true, false, false)]
    [InlineData("https://example.com/logo.png", false, true, false)]
    [InlineData("http://example.com/logo.png", false, true, false)]
    [InlineData("DATA:image/png;base64,AQID", false, false, true)]
    [InlineData("data:image/png,raw", false, false, false)]
    public void CanHandle_RecognizesSupportedSources(string path, bool local, bool http, bool base64)
    {
        using var client = new HttpClient(new ImageHandler(_ => throw new InvalidOperationException()));
        Assert.Equal(local, new LocalImageReader().CanHandle(path));
        Assert.Equal(http, new HttpImageReader(client).CanHandle(path));
        Assert.Equal(base64, new Base64ImageReader().CanHandle(path));
    }

    [Fact]
    public void Base64Reader_DecodesPayload()
    {
        Assert.Equal(new byte[] { 1, 2, 3 }, new Base64ImageReader().ReadImage("data:image/png;base64,AQID"));
    }

    [Theory]
    [InlineData("data:image/png;base64")]
    [InlineData("data:image/png,AQID")]
    public void Base64Reader_RejectsInvalidDataUri(string path)
    {
        Assert.Throws<ConversionException>(() => new Base64ImageReader().ReadImage(path));
    }

    [Fact]
    public void Base64Reader_WrapsInvalidPayload()
    {
        var error = Assert.Throws<ConversionException>(() => new Base64ImageReader().ReadImage("data:image/png;base64,%%%"));

        Assert.IsType<FormatException>(error.InnerException);
    }

    [Fact]
    public void LocalReader_ReturnsFileBytes()
    {
        byte[] expected = [0, 127, 255];
        var path = Path.GetTempFileName();

        try
        {
            File.WriteAllBytes(path, expected);
            Assert.Equal(expected, new LocalImageReader().ReadImage(path));
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    public void LocalReader_RejectsBlankPath(string? path)
    {
        Assert.Throws<ArgumentException>("path", () => new LocalImageReader().ReadImage(path!));
    }

    [Fact]
    public void LocalReader_WrapsMissingFileError()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".png");

        var error = Assert.Throws<ConversionException>(() => new LocalImageReader().ReadImage(path));

        Assert.IsType<FileNotFoundException>(error.InnerException);
    }

    [Fact]
    public void HttpReader_ReturnsResponseBytesFromRequestedUrl()
    {
        const string path = "https://example.com/logo.png";
        byte[] expected = [0, 127, 255];
        using var client = new HttpClient(new ImageHandler(request =>
        {
            Assert.Equal(HttpMethod.Get, request.Method);
            Assert.Equal(new Uri(path), request.RequestUri);
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(expected) };
        }));

        Assert.Equal(expected, new HttpImageReader(client).ReadImage(path));
    }

    [Fact]
    public void HttpReader_WrapsUnsuccessfulStatus()
    {
        using var client = new HttpClient(new ImageHandler(_ => new HttpResponseMessage(HttpStatusCode.NotFound)));

        var error = Assert.Throws<ConversionException>(() => new HttpImageReader(client).ReadImage("https://example.com/missing.png"));

        Assert.Equal(HttpStatusCode.NotFound, Assert.IsType<HttpRequestException>(error.InnerException).StatusCode);
    }

    private sealed class ImageHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(respond(request));
    }
}
