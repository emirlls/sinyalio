using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace Sinyalio.Media;

/// <summary>Minimal, structurally valid image files with the metadata blocks phones write.</summary>
public static class ImageBytes
{
    public const string GpsMarker = "GPSLatitude=40.9876";

    public static byte[] Jpeg(int width = 640, int height = 480)
    {
        var bytes = new List<byte> { 0xFF, 0xD8 };
        bytes.AddRange(Segment(0xE0, Encoding.ASCII.GetBytes("JFIF\0\u0001\u0001\0\0\u0001\0\u0001\0\0")));
        bytes.AddRange(Segment(0xE1, Encoding.ASCII.GetBytes("Exif\0\0" + GpsMarker)));
        bytes.AddRange(Segment(0xE1, Encoding.ASCII.GetBytes("http://ns.adobe.com/xap/1.0/\0<x:xmpmeta/>")));
        bytes.AddRange(Segment(0xFE, Encoding.ASCII.GetBytes("Camera comment")));
        var sof = new byte[] { 8, (byte)(height >> 8), (byte)height, (byte)(width >> 8), (byte)width, 1, 1, 0x11, 0 };
        bytes.AddRange(Segment(0xC0, sof));
        bytes.AddRange(Segment(0xDA, [1, 1, 0, 0, 0x3F, 0]));
        bytes.AddRange([0x12, 0x34, 0xFF, 0x00, 0x56]);
        bytes.AddRange([0xFF, 0xD9]);
        return bytes.ToArray();
    }

    public static byte[] Png(int width = 320, int height = 200)
    {
        var bytes = new List<byte> { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A };
        var header = new byte[13];
        BinaryPrimitives.WriteInt32BigEndian(header, width);
        BinaryPrimitives.WriteInt32BigEndian(header.AsSpan(4), height);
        header[8] = 8;
        header[9] = 2;
        bytes.AddRange(Chunk("IHDR", header));
        bytes.AddRange(Chunk("tEXt", Encoding.ASCII.GetBytes("Comment\0" + GpsMarker)));
        bytes.AddRange(Chunk("eXIf", Encoding.ASCII.GetBytes("MM\0*" + GpsMarker)));
        bytes.AddRange(Chunk("IDAT", [0x78, 0x9C, 0x01, 0x02]));
        bytes.AddRange(Chunk("IEND", []));
        return bytes.ToArray();
    }

    public static byte[] Webp(int width = 800, int height = 600)
    {
        var vp8x = new byte[10];
        vp8x[0] = 0x08 | 0x04; // EXIF and XMP present
        WriteUInt24(vp8x.AsSpan(4), width - 1);
        WriteUInt24(vp8x.AsSpan(7), height - 1);
        var body = new List<byte>(Encoding.ASCII.GetBytes("WEBP"));
        body.AddRange(RiffChunk("VP8X", vp8x));
        body.AddRange(RiffChunk("VP8 ", [0x10, 0x02, 0x00, 0x9D, 0x01, 0x2A, 0x20, 0x03, 0x58, 0x02]));
        body.AddRange(RiffChunk("EXIF", Encoding.ASCII.GetBytes(GpsMarker)));
        body.AddRange(RiffChunk("XMP ", Encoding.ASCII.GetBytes("<x:xmpmeta/>")));
        var riff = new List<byte>(Encoding.ASCII.GetBytes("RIFF"));
        riff.AddRange(LittleEndian(body.Count));
        riff.AddRange(body);
        return riff.ToArray();
    }

    public static bool Contains(byte[] bytes, string text) =>
        Encoding.ASCII.GetString(bytes).Contains(text, StringComparison.Ordinal);

    private static IEnumerable<byte> Segment(byte marker, byte[] payload)
    {
        var length = payload.Length + 2;
        return new byte[] { 0xFF, marker, (byte)(length >> 8), (byte)length }.Concat(payload);
    }

    private static IEnumerable<byte> Chunk(string type, byte[] data)
    {
        var length = new byte[4];
        BinaryPrimitives.WriteInt32BigEndian(length, data.Length);
        return length.Concat(Encoding.ASCII.GetBytes(type)).Concat(data).Concat(new byte[4]);
    }

    private static IEnumerable<byte> RiffChunk(string type, byte[] data)
    {
        var chunk = Encoding.ASCII.GetBytes(type).Concat(LittleEndian(data.Length)).Concat(data);
        return data.Length % 2 == 1 ? chunk.Append((byte)0) : chunk;
    }

    private static byte[] LittleEndian(int value)
    {
        var bytes = new byte[4];
        BinaryPrimitives.WriteInt32LittleEndian(bytes, value);
        return bytes;
    }

    private static void WriteUInt24(Span<byte> destination, int value)
    {
        destination[0] = (byte)value;
        destination[1] = (byte)(value >> 8);
        destination[2] = (byte)(value >> 16);
    }
}
