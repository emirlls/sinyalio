using System;
using System.Collections.Generic;
using Sinyalio.Enums;
using Volo.Abp.Application.Dtos;

namespace Sinyalio.Dtos.Organizations;

public class OrganizationSignalFilterDto
{
    public Guid? CategoryId { get; set; }

    public SignalStatus? Status { get; set; }

    /// <summary>Signals still observed on or after this time.</summary>
    public DateTime? From { get; set; }

    /// <summary>Signals first observed on or before this time.</summary>
    public DateTime? To { get; set; }
}

public class OrganizationSignalListInput : PagedResultRequestDto
{
    public Guid? CategoryId { get; set; }

    public SignalStatus? Status { get; set; }

    public DateTime? From { get; set; }

    public DateTime? To { get; set; }
}

/// <summary>A number of signals; when too few people stand behind it, <see cref="Suppressed"/> and no number.</summary>
public class InsightCellDto
{
    public int? SignalCount { get; set; }

    public bool Suppressed { get; set; }
}

public class CategoryInsightDto
{
    public Guid CategoryId { get; set; }

    public InsightCellDto Signals { get; set; } = default!;
}

public class OrganizationSummaryDto
{
    public InsightCellDto Total { get; set; } = default!;

    public InsightCellDto Open { get; set; } = default!;

    public InsightCellDto NewThisWeek { get; set; } = default!;

    /// <summary>Still open and first observed more than 30 days ago.</summary>
    public InsightCellDto LongRunning { get; set; } = default!;

    public InsightCellDto Resolved { get; set; } = default!;

    public List<CategoryInsightDto> ByCategory { get; set; } = [];

    /// <summary>The smallest number of people a shown number stands for.</summary>
    public int MinGroupSize { get; set; }

    /// <summary>Whether the organization has any areas; without them it sees nothing.</summary>
    public bool HasScope { get; set; }
}

public class CategoryTrendDto
{
    public Guid CategoryId { get; set; }

    public List<InsightCellDto> Cells { get; set; } = [];
}

public class OrganizationTrendDto
{
    /// <summary>The Monday each column starts on, oldest first.</summary>
    public List<DateTime> Weeks { get; set; } = [];

    public List<CategoryTrendDto> Series { get; set; } = [];
}

public class OrganizationExportFileDto
{
    public string FileName { get; set; } = default!;

    public string Content { get; set; } = default!;
}
