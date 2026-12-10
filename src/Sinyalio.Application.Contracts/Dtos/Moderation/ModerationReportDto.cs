using System;
using System.Collections.Generic;
using Sinyalio.Dtos.Reports;

namespace Sinyalio.Dtos.Moderation;

/// <summary>A report as a moderator reviews it: everything its owner sees, who the owner is and its moderation history.</summary>
public class ModerationReportDto : MyReportDto
{
    public Guid OwnerId { get; set; }

    public string? OwnerUserName { get; set; }

    /// <summary>The signal the published report counts towards.</summary>
    public Guid? SignalId { get; set; }

    /// <summary>Newest first.</summary>
    public List<ModerationCaseDto> Cases { get; set; } = [];
}
