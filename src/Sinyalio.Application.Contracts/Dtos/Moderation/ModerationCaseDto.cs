using System;
using Sinyalio.Enums;
using Volo.Abp.Application.Dtos;

namespace Sinyalio.Dtos.Moderation;

/// <summary>One submission of the report and what was decided about it.</summary>
public class ModerationCaseDto : EntityDto<Guid>
{
    public ModerationCaseStatus Status { get; set; }

    public ModerationDecision? Decision { get; set; }

    public ModerationReason? Reason { get; set; }

    public string? Note { get; set; }

    public DateTime CreationTime { get; set; }

    public DateTime? ResolvedAt { get; set; }

    public string? ResolvedByUserName { get; set; }

    /// <summary>Why this submission reached a moderator.</summary>
    public ScreeningFlag Reasons { get; set; }

    public int FlagCount { get; set; }
}
