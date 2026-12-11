using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.IO;
using Sinyalio.Constants;
using Volo.Abp;

namespace Sinyalio.Blobs;

/// <summary>A photo ready to store: its bytes without metadata, its type and size in pixels.</summary>
public record SanitizedImage(byte[] Content, string ContentType, int Width, int Height);

/// <summary>
/// Recognizes JPEG, PNG and WebP by their content (never by name or declared type) and removes the blocks that carry
/// metadata — EXIF (GPS position, camera, time), XMP, comments and text — without decoding or re-encoding the picture.
/// Anything else, or a file whose structure does not hold together, is refused.
/// </summary>
public static class ReportImageSanitizer
{
    private static readonly byte[] PngSignature = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
    private static readonly HashSet<string> PngMetadataChunks = ["eXIf", "tEXt", "iTXt", "zTXt", "tIME"];
    private static readonly HashSet<string> WebpMetadataChunks = ["EXIF", "XMP "];

    private const byte WebpExifFlag = 0x08;
    private const byte WebpXmpFlag = 0x04;

    public static SanitizedImage Sanitize(ReadOnlySpan<byte> file)
    {
        try
        {
            if (file.Length > 3 && file[0] == 0xFF && file[1] == 0xD8 && file[2] == 0xFF)
            {
                return Jpeg(file);
            }

            if (file.StartsWith(PngSignature))
            {
                return Png(file);
            }

            if (file.Length >= 12 && file[..4].SequenceEqual("RIFF"u8) && file.Slice(8, 4).SequenceEqual("WEBP"u8))
            {
                return Webp(file);
            }
        }
        catch (InvalidDataException)
        {
            // A broken structure is refused like an unknown type.
        }

        throw new BusinessException(ExceptionCodes.Report.UnsupportedMedia);
    }

    private static SanitizedImage Jpeg(ReadOnlySpan<byte> file)
    {
        var output = new MemoryStream(file.Length);
        output.Write(file[..2]);
        var (width, height) = (0, 0);
        var position = 2;
        while (true)
        {
            Require(position + 2 <= file.Length && file[position] == 0xFF);
            var marker = file[position + 1];
            if (marker == 0xDA)
            {
                // Start of scan: the compressed picture runs to the end of the file.
                Require(width > 0 && height > 0);
                output.Write(file[position..]);
                return new SanitizedImage(output.ToArray(), ReportConstants.JpegContentType, width, height);
            }

            if (marker is 0x01 or (>= 0xD0 and <= 0xD7) or 0xFF)
            {
                output.Write(file.Slice(position, marker == 0xFF ? 1 : 2));
                position += marker == 0xFF ? 1 : 2;
                continue;
            }

            Require(position + 4 <= file.Length);
            var length = BinaryPrimitives.ReadUInt16BigEndian(file[(position + 2)..]);
            var end = position + 2 + length;
            Require(length >= 2 && end <= file.Length);

            if (IsStartOfFrame(marker))
            {
                Require(length >= 7);
                height = BinaryPrimitives.ReadUInt16BigEndian(file[(position + 5)..]);
                width = BinaryPrimitives.ReadUInt16BigEndian(file[(position + 7)..]);
            }

            // APP1–APP15 (EXIF, XMP, ICC, maker data) and COM go; APP0 (JFIF) and the picture's own segments stay.
            var isMetadata = marker is (>= 0xE1 and <= 0xEF) or 0xFE;
            if (!isMetadata)
            {
                output.Write(file[position..end]);
            }

            position = end;
        }
    }

    private static bool IsStartOfFrame(byte marker) =>
        marker is >= 0xC0 and <= 0xCF and not 0xC4 and not 0xC8 and not 0xCC;

    private static SanitizedImage Png(ReadOnlySpan<byte> file)
    {
        var output = new MemoryStream(file.Length);
        output.Write(PngSignature);
        var (width, height) = (0, 0);
        var position = PngSignature.Length;
        while (true)
        {
            Require(position + 12 <= file.Length);
            var length = BinaryPrimitives.ReadInt32BigEndian(file[position..]);
            Require(length >= 0 && position + 12 + length <= file.Length);
            var type = System.Text.Encoding.ASCII.GetString(file.Slice(position + 4, 4));
            var end = position + 12 + length;

            if (position == PngSignature.Length)
            {
                Require(type == "IHDR" && length == 13);
                width = BinaryPrimitives.ReadInt32BigEndian(file[(position + 8)..]);
                height = BinaryPrimitives.ReadInt32BigEndian(file[(position + 12)..]);
                Require(width > 0 && height > 0);
            }

            if (!PngMetadataChunks.Contains(type))
            {
                output.Write(file[position..end]);
            }

            if (type == "IEND")
            {
                return new SanitizedImage(output.ToArray(), ReportConstants.PngContentType, width, height);
            }

            position = end;
        }
    }

    private static SanitizedImage Webp(ReadOnlySpan<byte> file)
    {
        var body = new MemoryStream(file.Length);
        body.Write("WEBP"u8);
        var (width, height) = (0, 0);
        var riffEnd = Math.Min(file.Length, 8 + BinaryPrimitives.ReadInt32LittleEndian(file[4..]));
        var position = 12;
        while (position + 8 <= riffEnd)
        {
            var type = System.Text.Encoding.ASCII.GetString(file.Slice(position, 4));
            var size = BinaryPrimitives.ReadInt32LittleEndian(file[(position + 4)..]);
            var dataStart = position + 8;
            var end = dataStart + size + (size % 2);
            Require(size >= 0 && dataStart + size <= file.Length);
            var data = file.Slice(dataStart, size);

            if (!WebpMetadataChunks.Contains(type))
            {
                var chunk = file[position..Math.Min(end, file.Length)].ToArray();
                if (type == "VP8X")
                {
                    Require(size >= 10);
                    chunk[8] &= unchecked((byte)~(WebpExifFlag | WebpXmpFlag));
                    width = 1 + ReadUInt24(data[4..]);
                    height = 1 + ReadUInt24(data[7..]);
                }
                else if (type == "VP8 " && width == 0)
                {
                    Require(size >= 10 && data[3] == 0x9D && data[4] == 0x01 && data[5] == 0x2A);
                    width = BinaryPrimitives.ReadUInt16LittleEndian(data[6..]) & 0x3FFF;
                    height = BinaryPrimitives.ReadUInt16LittleEndian(data[8..]) & 0x3FFF;
                }
                else if (type == "VP8L" && width == 0)
                {
                    Require(size >= 5 && data[0] == 0x2F);
                    var bits = BinaryPrimitives.ReadUInt32LittleEndian(data[1..]);
                    width = (int)(bits & 0x3FFF) + 1;
                    height = (int)((bits >> 14) & 0x3FFF) + 1;
                }

                body.Write(chunk);
            }

            position = end;
        }

        Require(width > 0 && height > 0);
        var output = new MemoryStream((int)body.Length + 8);
        output.Write("RIFF"u8);
        Span<byte> size32 = stackalloc byte[4];
        BinaryPrimitives.WriteInt32LittleEndian(size32, (int)body.Length);
        output.Write(size32);
        body.Position = 0;
        body.CopyTo(output);
        return new SanitizedImage(output.ToArray(), ReportConstants.WebpContentType, width, height);
    }

    private static int ReadUInt24(ReadOnlySpan<byte> bytes) => bytes[0] | (bytes[1] << 8) | (bytes[2] << 16);

    private static void Require(bool condition)
    {
        if (!condition)
        {
            throw new InvalidDataException();
        }
    }
}
