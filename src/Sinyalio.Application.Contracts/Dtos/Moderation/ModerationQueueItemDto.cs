using System;
using Sinyalio.Enums;
using Volo.Abp.Application.Dtos;

namespace Sinyalio.Dtos.Moderation;

public class ModerationQueueItemDto : EntityDto<Guid>
{
    public string Title { get; set; } = default!;

    public Guid CategoryId { get; set; }

    public Guid? SubCategoryId { get; set; }

    public string AreaPath { get; set; } = default!;

    public ReportVisibility Visibility { get; set; }

    public DateTime ObservedAt { get; set; }

    public DateTime SubmittedAt { get; set; }

    public int AttachmentCount { get; set; }
}
