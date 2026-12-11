namespace Sinyalio.Constants;

public static class ReportConstants
{
    public const int TitleMinLength = 5;
    public const int TitleMaxLength = 120;
    public const int DescriptionMinLength = 10;
    public const int DescriptionMaxLength = 2000;
    public const int EnumMaxLength = 32;
    public const int BlobNameMaxLength = 128;
    public const int ContentTypeMaxLength = 64;
    public const int Sha256Length = 64;

    /// <summary>The largest upload request: the photo limit (10 MB by default) plus room for the form.</summary>
    public const long AttachmentRequestSizeLimitInBytes = 11 * 1024 * 1024;

    public const string ContainerName = "report-media";

    public const int MediaCleanupPeriodMilliseconds = 6 * 60 * 60 * 1_000;
    public const string MediaCleanupLockName = "Sinyalio:ReportMediaRetentionWorker";
    public const string JpegContentType = "image/jpeg";
    public const string PngContentType = "image/png";
    public const string WebpContentType = "image/webp";
}
