using Volo.Abp.Content;

namespace Sinyalio.Dtos.Reports;

/// <summary>A photo for a report draft; only JPEG, PNG and WebP are kept, recognized by their content.</summary>
public class ReportAttachmentUploadDto
{
    public IRemoteStreamContent File { get; set; } = default!;
}
