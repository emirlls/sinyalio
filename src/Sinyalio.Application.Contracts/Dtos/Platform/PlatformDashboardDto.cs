using System;
using System.Collections.Generic;
using Sinyalio.Enums;

namespace Sinyalio.Dtos.Platform;

public class PlatformDashboardInput
{
    public DashboardPeriod Period { get; set; } = DashboardPeriod.Week;
}

public class PlatformDashboardDto
{
    public DashboardPeriod Period { get; set; }

    /// <summary>Daily buckets for a week or month, monthly buckets for a year; oldest first, the current one last.</summary>
    public List<ActivityBucketDto> Activity { get; set; } = [];

    public PlatformTotalsDto Totals { get; set; } = new();

    public List<CitySignalsDto> ByCity { get; set; } = [];

    public List<CategorySignalsDto> ByCategory { get; set; } = [];

    public List<GrowingSignalDto> FastestGrowing { get; set; } = [];

    public ModerationStatsDto Moderation { get; set; } = new();

    public CommunityStatsDto Community { get; set; } = new();

    public SystemStatusDto System { get; set; } = new();
}

public class ActivityBucketDto
{
    public DateTime Date { get; set; }

    public int Reports { get; set; }

    public int NewUsers { get; set; }

    public int Confirmations { get; set; }
}

/// <summary>The period's totals with the same-length period before it, for trend arrows.</summary>
public class PlatformTotalsDto
{
    public int Reports { get; set; }

    public int ReportsPrevious { get; set; }

    public int NewUsers { get; set; }

    public int NewUsersPrevious { get; set; }

    public int Confirmations { get; set; }

    public int ConfirmationsPrevious { get; set; }

    /// <summary>Open now; a past value is not kept, so it has no trend.</summary>
    public int OpenSignals { get; set; }
}

public class CitySignalsDto
{
    public Guid CityId { get; set; }

    public string CityName { get; set; } = default!;

    public int Signals { get; set; }
}

public class CategorySignalsDto
{
    public Guid CategoryId { get; set; }

    public int Signals { get; set; }
}

public class GrowingSignalDto
{
    public Guid SignalId { get; set; }

    public string Title { get; set; } = default!;

    public Guid CategoryId { get; set; }

    /// <summary>Reports joined and confirmations received in the period.</summary>
    public int Gained { get; set; }
}

public class ReasonCountDto
{
    public ScreeningFlag Reason { get; set; }

    public int Count { get; set; }
}

public class ModerationStatsDto
{
    /// <summary>Open cases by screening reason; a case held for two reasons counts under both.</summary>
    public List<ReasonCountDto> QueueByReason { get; set; } = [];

    /// <summary>Decisions in the period, by screening or by a moderator.</summary>
    public int Decisions { get; set; }

    public int AutoPublished { get; set; }

    /// <summary>AutoPublished / Decisions, 0..1; 0 when nothing was decided.</summary>
    public double AutoPublishedShare { get; set; }

    public int OpenFlags { get; set; }

    /// <summary>Median minutes to a moderator's decision; null when none was made in the period.</summary>
    public double? MedianDecisionMinutes { get; set; }

    public int OnProbation { get; set; }
}

/// <summary>What citizens say about whether problems are gone.</summary>
public class CommunityStatsDto
{
    /// <summary>"The problem is gone" votes in the period.</summary>
    public int ResolvedVotes { get; set; }

    /// <summary>Published signals now resolved or watched after resolving.</summary>
    public int ResolvedSignals { get; set; }
}

public class SystemStatusDto
{
    public DateTime? LastBackupAt { get; set; }
}
