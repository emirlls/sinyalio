using System;

namespace Sinyalio.Dtos.Moderation;

public class MoveReportDto
{
    /// <summary>The signal to move the report to; leave empty to start a new one.</summary>
    public Guid? SignalId { get; set; }
}
