using System;
using Sinyalio.Enums;

namespace Sinyalio.Dtos.Reports;

/// <summary>A report draft as the owner writes it; the place is a WGS 84 point.</summary>
public class ReportSaveDto
{
    public string Title { get; set; } = default!;

    public string Description { get; set; } = default!;

    public Guid CategoryId { get; set; }

    public Guid? SubCategoryId { get; set; }

    /// <summary>When the problem was seen (UTC); not in the future, not older than the configured number of days.</summary>
    public DateTime ObservedAt { get; set; }

    public ReportVisibility Visibility { get; set; }

    public double Latitude { get; set; }

    public double Longitude { get; set; }
}
