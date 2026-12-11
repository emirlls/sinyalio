using System;
using Sinyalio.Constants;
using Volo.Abp;
using Volo.Abp.Domain.Entities;

namespace Sinyalio.Entities.Reports;

/// <summary>A photo of a report, stored without its metadata in the report media container.</summary>
public class ReportAttachment : Entity<Guid>
{
    public Guid ReportId { get; private set; }

    public string BlobName { get; private set; } = default!;

    public string ContentType { get; private set; } = default!;

    public long Size { get; private set; }

    /// <summary>Hex SHA-256 of the stored bytes; finds the same photo used twice.</summary>
    public string Sha256 { get; private set; } = default!;

    public int Width { get; private set; }

    public int Height { get; private set; }

    protected ReportAttachment()
    {
    }

    public ReportAttachment(Guid id, Guid reportId, string blobName, string contentType, long size, string sha256, int width, int height)
        : base(id)
    {
        ReportId = reportId;
        BlobName = Check.NotNullOrWhiteSpace(blobName, nameof(blobName), ReportConstants.BlobNameMaxLength);
        ContentType = Check.NotNullOrWhiteSpace(contentType, nameof(contentType), ReportConstants.ContentTypeMaxLength);
        Size = size;
        Sha256 = Check.Length(sha256, nameof(sha256), ReportConstants.Sha256Length, ReportConstants.Sha256Length)!;
        Width = width;
        Height = height;
    }
}
