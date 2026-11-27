using MarkdownForge.Core.Exceptions;
using MarkdownForge.Core.Interfaces;
using MarkdownForge.Core.Models;
using System.Buffers.Binary;

namespace MarkdownForge.Infrastructure.Services
{
    public sealed class ImageInspector : IImageInspector
    {
        private static readonly int PngDpiChuckType = BinaryPrimitives.ReadInt32BigEndian("pHYs"u8);
        private static readonly int PngIdatChunkType = BinaryPrimitives.ReadInt32BigEndian("IDAT"u8);
        private static readonly int PngIhdrChunkType = BinaryPrimitives.ReadInt32BigEndian("IHDR"u8);
        private static readonly int PngIendChunkType = BinaryPrimitives.ReadInt32BigEndian("IEND"u8);

        private static ReadOnlySpan<byte> PngSignature
        {
            get
            {
                return new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A };
            }
        }
        private static ReadOnlySpan<byte> JpegSignature
        {
            get
            {
                return new byte[] { 0xFF, 0xD8, 0xFF };
            }
        }
        private static ReadOnlySpan<byte> Gif87aSignature
        {
            get
            {
                return "GIF87a"u8;
            }
        }
        private static ReadOnlySpan<byte> Gif89aSignature
        {
            get
            {
                return "GIF89a"u8;
            }
        }

        private static bool IsPng(ReadOnlySpan<byte> imageData)
        {
            return imageData.Length >= PngSignature.Length && imageData.Slice(0, PngSignature.Length).SequenceEqual(PngSignature);
        }

        private static bool IsJpeg(ReadOnlySpan<byte> imageData)
        {
            return imageData.Length >= JpegSignature.Length && imageData.Slice(0, JpegSignature.Length).SequenceEqual(JpegSignature);
        }

        private static bool IsGif(ReadOnlySpan<byte> imageData)
        {
            return imageData.Length >= Gif87aSignature.Length && imageData.Slice(0, Gif87aSignature.Length).SequenceEqual(Gif87aSignature) ||
                   imageData.Length >= Gif89aSignature.Length && imageData.Slice(0, Gif89aSignature.Length).SequenceEqual(Gif89aSignature);
        }

        public ImageInfo Inspect(byte[] imageData)
        {
            if (IsPng(imageData))
            {
                int width = BinaryPrimitives.ReadInt32BigEndian(imageData.AsSpan(16, 4));
                int height = BinaryPrimitives.ReadInt32BigEndian(imageData.AsSpan(20, 4));
                int? dpi = ReadPngDpi(imageData);
                return new ImageInfo("image/png", width, height, dpi);

            }
            else if (IsJpeg(imageData))
            {
                return ReadJpeg(imageData);

            }
            else if (IsGif(imageData))
            {
                int width = BinaryPrimitives.ReadInt16LittleEndian(imageData.AsSpan(6, 2));
                int height = BinaryPrimitives.ReadInt16LittleEndian(imageData.AsSpan(8, 2));
                return new ImageInfo("image/gif", width, height, null);

            }
            
            throw new NotSupportedException("Unsupported image format.");

        }

        private static int? ReadPngDpi(byte[] data)
        {
            int offset = 8;
            while (offset + 8 <data.Length)
            {
                int chunkLength = BinaryPrimitives.ReadInt32BigEndian(data.AsSpan(offset, 4));
                int chunkType = BinaryPrimitives.ReadInt32BigEndian(data.AsSpan(offset + 4, 4));
                if (chunkType == PngIendChunkType || chunkType == PngIdatChunkType)
                {
                    break; // Invalid chunk length

                }

                if (chunkType == PngDpiChuckType)
                {
                    int pixelsPerUnitX = BinaryPrimitives.ReadInt32BigEndian(data.AsSpan(offset + 8, 4));
                    int unitSpecifier = data[offset + 12];

                    if (unitSpecifier == 1) // Meters
                    {
                        var dpi = (int)Math.Round(pixelsPerUnitX * 0.0254); // Convert pixels per meter to DPI

                        if (dpi <= 0)
                        {
                            return null; // Invalid DPI value

                        }

                        return dpi;
                    }
                    else
                    {
                        return null; // Unknown unit, cannot determine DPI

                    }

                }

                if (chunkLength > data.Length - offset - 12)
                {
                    break; // Invalid chunk length

                }

                offset += 8 + chunkLength + 4; // Move to the next chunk (length + type + data + CRC)
            }

            return null; // No pHYs chunk found, DPI not available

        }

        private static ImageInfo ReadJpeg(byte[] data)
        {
            int width = 0;
            int height = 0;
            int? dpi = null;
            int offset = 2; // Skip the initial SOI marker (0xFFD8)

            while (offset + 1 < data.Length) // Ensure there's enough data for a marker
            {
                if (data[offset] != 0xFF)
                {
                    throw new ConversionException("Invalid JPEG format: Expected marker at offset {offset}.");

                }

                byte marker = data[offset + 1];
                if (marker == 0xFF) // Skip padding bytes
                {
                    offset++;
                    continue;

                }
                else if (marker == 0xE0) // APP0 marker (JFIF)
                {
                    if (offset + 4 >= data.Length)
                    {
                        throw new ConversionException("Invalid JPEG format: Unexpected end of data.");

                    }

                    int segmentLength = BinaryPrimitives.ReadInt16BigEndian(data.AsSpan(offset + 2, 2));
                    if (offset + 2 + segmentLength > data.Length)
                    {
                        throw new ConversionException("Invalid JPEG format: APP0 segment length exceeds data length.");

                    }

                    if (segmentLength >= 14 &&
                        data[offset + 4] == 'J' &&
                        data[offset + 5] == 'F' &&
                        data[offset + 6] == 'I' &&
                        data[offset + 7] == 'F' &&
                        data[offset + 8] == 0x00)
                    {
                        int xDensity = BinaryPrimitives.ReadInt16BigEndian(data.AsSpan(offset + 12, 2));
                        if (xDensity > 0)
                        {
                            byte unitSpecifier = data[offset + 11];
                            if (unitSpecifier == 1) // inches
                            {
                                dpi = xDensity;

                            }
                            else if (unitSpecifier == 2) // centimeters
                            {
                                dpi = (int)Math.Round(xDensity * 2.54); // Convert pixels per cm to DPI

                            }

                        }

                    }

                }
                else if (marker >= 0xC0 && marker <= 0xC3) // SOF markers
                {
                    if (offset + 9 > data.Length)
                    {
                        throw new ConversionException("Invalid JPEG format: SOF segment length exceeds data length.");

                    }

                    height = BinaryPrimitives.ReadInt16BigEndian(data.AsSpan(offset + 5, 2));
                    width = BinaryPrimitives.ReadInt16BigEndian(data.AsSpan(offset + 7, 2));

                    return new ImageInfo("image/jpeg", width, height, dpi);
                }
                else if (marker >= 0xD0 && marker <= 0xD7) // RST markers
                {
                    offset += 2; // Skip the RST marker
                    continue;
                }
                else if (marker == 0xDA) // SOS marker
                {
                    break; // Start of Scan, no more headers after this

                }

                if (offset + 4 > data.Length)
                {
                    throw new ConversionException("Invalid JPEG format: Unexpected end of data.");

                }

                int length = BinaryPrimitives.ReadInt16BigEndian(data.AsSpan(offset + 2, 2));
                if (length < 2)
                {
                    throw new ConversionException("Invalid JPEG format: Segment length must be at least 2.");

                }

                offset += 2;
            }

            throw new ConversionException("Invalid JPEG format: No SOF marker found to determine image dimensions.");
        }
    }
}
