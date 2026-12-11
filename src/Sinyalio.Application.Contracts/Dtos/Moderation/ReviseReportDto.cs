using System;
using Sinyalio.Enums;

namespace Sinyalio.Dtos.Moderation;

/// <summary>A new decision on a report, whatever was decided before.</summary>
public class ReviseReportDto
{
    /// <summary>True publishes the report; false takes it down with <see cref="Reason"/>.</summary>
    public bool Publish { get; set; }

    /// <summary>Required when taking the report down; shown to its owner.</summary>
    public ModerationReason? Reason { get; set; }

    /// <summary>Required when the reason is Other.</summary>
    public string? Note { get; set; }

    /// <summary>The signal a published report joins; leave empty to join the best match or start a new one.</summary>
    public Guid? SignalId { get; set; }
}
