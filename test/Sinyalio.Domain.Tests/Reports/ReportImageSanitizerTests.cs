using System;
using System.Buffers.Binary;
using System.Text;
using Shouldly;
using Sinyalio.Blobs;
using Sinyalio.Constants;
using Sinyalio.Media;
using Volo.Abp;
using Xunit;

namespace Sinyalio.Reports;

public class ReportImageSanitizerTests
{
    [Fact]
    public void A_jpeg_loses_its_exif_xmp_and_comments_but_keeps_its_picture()
    {
        var image = ReportImageSanitizer.Sanitize(ImageBytes.Jpeg(640, 480));

        image.ContentType.ShouldBe(ReportConstants.JpegContentType);
        (image.Width, image.Height).ShouldBe((640, 480));
        ImageBytes.Contains(image.Content, ImageBytes.GpsMarker).ShouldBeFalse();
        ImageBytes.Contains(image.Content, "xmpmeta").ShouldBeFalse();
        ImageBytes.Contains(image.Content, "Camera comment").ShouldBeFalse();
        ImageBytes.Contains(image.Content, "JFIF").ShouldBeTrue();
        image.Content[^2..].ShouldBe(new byte[] { 0xFF, 0xD9 });
    }

    [Fact]
    public void A_png_loses_its_text_and_exif_chunks()
    {
        var image = ReportImageSanitizer.Sanitize(ImageBytes.Png(320, 200));

        image.ContentType.ShouldBe(ReportConstants.PngContentType);
        (image.Width, image.Height).ShouldBe((320, 200));
        ImageBytes.Contains(image.Content, ImageBytes.GpsMarker).ShouldBeFalse();
        ImageBytes.Contains(image.Content, "IDAT").ShouldBeTrue();
        ImageBytes.Contains(image.Content, "IEND").ShouldBeTrue();
    }

    [Fact]
    public void A_webp_loses_its_exif_and_xmp_chunks_and_says_so_in_its_header()
    {
        var image = ReportImageSanitizer.Sanitize(ImageBytes.Webp(800, 600));

        image.ContentType.ShouldBe(ReportConstants.WebpContentType);
        (image.Width, image.Height).ShouldBe((800, 600));
        ImageBytes.Contains(image.Content, ImageBytes.GpsMarker).ShouldBeFalse();
        ImageBytes.Contains(image.Content, "xmpmeta").ShouldBeFalse();
        BinaryPrimitives.ReadInt32LittleEndian(image.Content.AsSpan(4)).ShouldBe(image.Content.Length - 8);
        (image.Content[20] & 0x0C).ShouldBe(0);
    }

    [Theory]
    [InlineData("<html><script>alert(1)</script></html>")]
    [InlineData("%PDF-1.7 not a photo")]
    [InlineData("")]
    public void Anything_but_a_photo_is_refused(string content)
    {
        Should.Throw<BusinessException>(() => ReportImageSanitizer.Sanitize(Encoding.ASCII.GetBytes(content)))
            .Code.ShouldBe(ExceptionCodes.Report.UnsupportedMedia);
    }

    [Fact]
    public void A_truncated_jpeg_is_refused()
    {
        var jpeg = ImageBytes.Jpeg();

        Should.Throw<BusinessException>(() => ReportImageSanitizer.Sanitize(jpeg[..20]))
            .Code.ShouldBe(ExceptionCodes.Report.UnsupportedMedia);
    }
}
