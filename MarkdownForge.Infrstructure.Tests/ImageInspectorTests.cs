using MarkdownForge.Core.Exceptions;
using MarkdownForge.Core.Models;
using MarkdownForge.Infrastructure.Services;

namespace MarkdownForge.Infrastructure.Tests;

public class ImageInspectorTests
{
    private readonly ImageInspector _inspector = new();

    [Theory]
    [InlineData("89504E470D0A1A0A0000000D4948445200000140000000F0080200000000000000", null)]
    [InlineData("89504E470D0A1A0A0000000D4948445200000140000000F0080200000000000000000000097048597300002E2300002E230100000000", 300)]
    public void Inspect_ReadsPngDimensionsAndOptionalResolution(string header, int? dpi)
    {
        Assert.Equal(new ImageInfo("image/png", 320, 240, dpi), _inspector.Inspect(Convert.FromHexString(header)));
    }

    [Theory]
    [InlineData("474946383761")]
    [InlineData("474946383961")]
    public void Inspect_ReadsGifLogicalScreenDimensions(string signature)
    {
        var data = Convert.FromHexString(signature + "4001F000000000");

        Assert.Equal(new ImageInfo("image/gif", 320, 240, null), _inspector.Inspect(data));
    }

    [Theory]
    [InlineData("", null)]
    [InlineData("FFE000104A46494600010101012C012C0000", 300)]
    [InlineData("FFE000104A46494600010102007600760000", 300)]
    [InlineData("FFE000104A46494600010100000100010000", null)]
    public void Inspect_ReadsJpegFrameDimensionsAndJfifResolution(string app0, int? dpi)
    {
        const string startOfImage = "FFD8";
        const string baselineFrame = "FFC0000B0800F0014001011100";
        var data = Convert.FromHexString(startOfImage + app0 + baselineFrame);

        Assert.Equal(new ImageInfo("image/jpeg", 320, 240, dpi), _inspector.Inspect(data));
    }

    [Theory]
    [InlineData("")]
    [InlineData("52494646")]
    public void Inspect_RejectsUnrecognizedFormat(string data)
    {
        Assert.Throws<NotSupportedException>(() => _inspector.Inspect(Convert.FromHexString(data)));
    }

    [Theory]
    [InlineData("FFD8FFE00010")]
    [InlineData("FFD8FFC0000B08")]
    [InlineData("FFD8FFDA")]
    public void Inspect_RejectsJpegWithoutCompleteFrame(string data)
    {
        Assert.Throws<ConversionException>(() => _inspector.Inspect(Convert.FromHexString(data)));
    }
}
