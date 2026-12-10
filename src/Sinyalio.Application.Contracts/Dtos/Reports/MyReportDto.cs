using System;
using System.Collections.Generic;
using Sinyalio.Enums;
using Volo.Abp.Application.Dtos;

namespace Sinyalio.Dtos.Reports;

/// <summary>A report as its owner sees it, exact place included.</summary>
public class MyReportDto : EntityDto<Guid>
{
    public string Title { get; set; } = default!;

    public string Description { get; set; } = default!;

    public Guid CategoryId { get; set; }

    public Guid? SubCategoryId { get; set; }

    public DateTime ObservedAt { get; set; }

    public ReportVisibility Visibility { get; set; }

    public ReportStatus Status { get; set; }

    public ModerationStatus ModerationStatus { get; set; }

    /// <summary>Why the last moderator decision went against the report.</summary>
    public ModerationReason? ModerationReason { get; set; }

    /// <summary>The moderator's note with the last decision.</summary>
    public string? ModerationNote { get; set; }

    public double Latitude { get; set; }

    public double Longitude { get; set; }

    public Guid AreaId { get; set; }

    /// <summary>The smallest area holding the place, with its parents, e.g. "Caferağa Mahallesi, Kadıköy, İstanbul".</summary>
    public string AreaPath { get; set; } = default!;

    public DateTime CreationTime { get; set; }

    public DateTime? SubmittedAt { get; set; }

    public DateTime? WithdrawnAt { get; set; }

    public List<ReportAttachmentDto> Attachments { get; set; } = [];
}
