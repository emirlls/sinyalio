using Sinyalio.Constants;
using Volo.Abp.BlobStoring;

namespace Sinyalio.Blobs;

/// <summary>Photos of reports, stored after <see cref="ReportImageSanitizer"/> removed their metadata.</summary>
[BlobContainerName(ReportConstants.ContainerName)]
public class ReportMediaContainer
{
}
