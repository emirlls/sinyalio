using System.Collections.Generic;
using System;
using System.IO;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Options;
using Sinyalio.Blobs;
using Sinyalio.Constants;
using Sinyalio.Entities.Reports;
using Volo.Abp;
using Volo.Abp.BlobStoring;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Services;

namespace Sinyalio.Managers.Reports;

/// <summary>A stored photo's bytes and type.</summary>
public record ReportAttachmentFile(Stream Content, string ContentType);

/// <summary>
/// Photos of report drafts: checks size and type, removes metadata before anything is stored
/// (<see cref="ReportImageSanitizer"/>), and keeps the bytes in <see cref="ReportMediaContainer"/>.
/// </summary>
public class ReportAttachmentManager : DomainService
{
    private readonly IBlobContainer<ReportMediaContainer> _blobContainer;
    private readonly ReportOptions _options;

    public ReportAttachmentManager(IBlobContainer<ReportMediaContainer> blobContainer, IOptions<ReportOptions> options)
    {
        _blobContainer = blobContainer;
        _options = options.Value;
    }

    public async Task<ReportAttachment> AddAsync(Report report, Stream content, CancellationToken cancellationToken = default)
    {
        var bytes = await ReadAtMostAsync(content, _options.MaxAttachmentBytes, cancellationToken);
        var image = ReportImageSanitizer.Sanitize(bytes);
        var id = GuidGenerator.Create();
        var attachment = new ReportAttachment(id, report.Id, BlobName(report.Id, id), image.ContentType, image.Content.LongLength,
            Convert.ToHexStringLower(SHA256.HashData(image.Content)), image.Width, image.Height);

        // The report's own rules (draft only, how many, no repeats) are checked before anything is stored.
        report.AddAttachment(attachment, _options.MaxAttachments);
        await _blobContainer.SaveAsync(attachment.BlobName, image.Content, overrideExisting: true, cancellationToken);
        return attachment;
    }

    public async Task RemoveAsync(Report report, Guid attachmentId, CancellationToken cancellationToken = default)
    {
        var attachment = report.RemoveAttachment(attachmentId) ?? throw new EntityNotFoundException(typeof(ReportAttachment), attachmentId);
        await _blobContainer.DeleteAsync(attachment.BlobName, cancellationToken);
    }

    /// <summary>Deletes the stored files of photos already taken off their report.</summary>
    public async Task DeleteFilesAsync(IEnumerable<ReportAttachment> attachments, CancellationToken cancellationToken = default)
    {
        foreach (var attachment in attachments)
        {
            await _blobContainer.DeleteAsync(attachment.BlobName, cancellationToken);
        }
    }

    public async Task<ReportAttachmentFile> GetAsync(Report report, Guid attachmentId, CancellationToken cancellationToken = default)
    {
        var attachment = FindAttachment(report, attachmentId);
        var content = await _blobContainer.GetOrNullAsync(attachment.BlobName, cancellationToken)
                      ?? throw new EntityNotFoundException(typeof(ReportAttachment), attachmentId);
        return new ReportAttachmentFile(content, attachment.ContentType);
    }

    private static ReportAttachment FindAttachment(Report report, Guid attachmentId)
    {
        foreach (var attachment in report.Attachments)
        {
            if (attachment.Id == attachmentId)
            {
                return attachment;
            }
        }

        throw new EntityNotFoundException(typeof(ReportAttachment), attachmentId);
    }

    private static string BlobName(Guid reportId, Guid attachmentId) => $"{reportId:N}/{attachmentId:N}";

    /// <summary>Reads the whole stream, refusing it as soon as it passes <paramref name="limit"/> bytes.</summary>
    private static async Task<byte[]> ReadAtMostAsync(Stream content, long limit, CancellationToken cancellationToken)
    {
        using var buffer = new MemoryStream();
        var chunk = new byte[81920];
        int read;
        while ((read = await content.ReadAsync(chunk, cancellationToken)) > 0)
        {
            if (buffer.Length + read > limit)
            {
                throw new BusinessException(ExceptionCodes.Report.AttachmentTooLarge)
                    .WithData("maxMegabytes", limit / (1024 * 1024));
            }

            buffer.Write(chunk, 0, read);
        }

        return buffer.ToArray();
    }
}
