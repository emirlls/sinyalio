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

    /// <summary>Why the report reached a moderator.</summary>
    public ScreeningFlag Reasons { get; set; }

    public int FlagCount { get; set; }

    /// <summary>The case's decision, in the published and decided views.</summary>
    public ModerationDecision? Decision { get; set; }

    public DateTime? ResolvedAt { get; set; }
}
