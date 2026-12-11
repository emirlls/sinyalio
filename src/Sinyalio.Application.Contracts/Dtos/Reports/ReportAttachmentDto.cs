using System;
using Volo.Abp.Application.Dtos;

namespace Sinyalio.Dtos.Reports;

public class ReportAttachmentDto : EntityDto<Guid>
{
    public string ContentType { get; set; } = default!;

    public long Size { get; set; }

    public int Width { get; set; }

    public int Height { get; set; }
}
