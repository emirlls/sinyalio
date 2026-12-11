using System;
using System.Collections.Generic;
using Sinyalio.Dtos.Reports;
using Sinyalio.Enums;

namespace Sinyalio.Dtos.Moderation;

/// <summary>A report as a moderator reviews it: everything its owner sees, who the owner is and its moderation history.</summary>
public class ModerationReportDto : MyReportDto
{
    public Guid OwnerId { get; set; }

    public string? OwnerUserName { get; set; }

    /// <summary>The signal the published report counts towards.</summary>
    public Guid? SignalId { get; set; }

    /// <summary>The owner's reports wait for a moderator until one lifts the probation.</summary>
    public bool OwnerOnProbation { get; set; }

    /// <summary>Why the newest case reached a moderator; none when the report was published at once.</summary>
    public ScreeningFlag Reasons { get; set; }

    /// <summary>The newest decision on the report, if any.</summary>
    public ModerationDecision? Decision { get; set; }

    /// <summary>Newest first.</summary>
    public List<ModerationCaseDto> Cases { get; set; } = [];
}
