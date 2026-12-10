using System;

namespace Sinyalio.Dtos.Moderation;

public class ApproveReportDto
{
    /// <summary>A corrected category; leave empty to keep the owner's.</summary>
    public Guid? CategoryId { get; set; }

    public Guid? SubCategoryId { get; set; }

    public string? Note { get; set; }

    /// <summary>The signal the report joins; leave empty to start a new one.</summary>
    public Guid? SignalId { get; set; }
}
