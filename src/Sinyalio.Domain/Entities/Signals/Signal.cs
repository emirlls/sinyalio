using System;
using NetTopologySuite.Geometries;
using Sinyalio.Enums;
using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;

namespace Sinyalio.Entities.Signals;

/// <summary>
/// A shared problem many reports point to (spec §3.2). Its counters are a cache of its active reports and are rebuilt
/// with <see cref="Apply"/>; the reports themselves stay independent records linked through <see cref="SignalReport"/>.
/// </summary>
public class Signal : AuditedAggregateRoot<Guid>
{
    public string Title { get; private set; } = default!;

    public string? Summary { get; private set; }

    public Guid CategoryId { get; private set; }

    /// <summary>Public: the centre of the reports' generalized points, never an exact location.</summary>
    public Point Center { get; private set; } = default!;

    public Guid AreaId { get; private set; }

    public DateTime FirstObservedAt { get; private set; }

    public DateTime LastObservedAt { get; private set; }

    public int ReportCount { get; private set; }

    /// <summary>Independent people behind the reports.</summary>
    public int ContributorCount { get; private set; }

    public SignalStatus Status { get; private set; }

    public InstitutionStatus InstitutionStatus { get; private set; }

    /// <summary>Shown publicly only while at least one approved report belongs to it.</summary>
    public bool IsPublished { get; private set; }

    public DateTime? LastCalculatedAt { get; private set; }

    protected Signal()
    {
    }

    public Signal(Guid id, string title, Guid categoryId, Point center, Guid areaId, DateTime observedAt)
        : base(id)
    {
        Title = Check.NotNullOrWhiteSpace(title, nameof(title));
        CategoryId = categoryId;
        Center = Check.NotNull(center, nameof(center));
        AreaId = areaId;
        FirstObservedAt = observedAt;
        LastObservedAt = observedAt;
        Status = SignalStatus.Emerging;
        InstitutionStatus = InstitutionStatus.None;
    }

    /// <summary>
    /// Takes the counters rebuilt from the active reports. With none left the signal leaves the public map but keeps
    /// its place; while the status is automatic (emerging/active) the contributor threshold decides it.
    /// </summary>
    public void Apply(SignalStatistics stats, int activeThreshold, DateTime now)
    {
        LastCalculatedAt = now;
        ReportCount = stats.ReportCount;
        ContributorCount = stats.ContributorCount;
        IsPublished = stats.ReportCount > 0;
        if (!IsPublished)
        {
            return;
        }

        FirstObservedAt = stats.FirstObservedAt ?? FirstObservedAt;
        LastObservedAt = stats.LastObservedAt ?? LastObservedAt;
        Center = stats.Center ?? Center;
        AreaId = stats.AreaId ?? AreaId;
        if (Status is SignalStatus.Emerging or SignalStatus.Active)
        {
            Status = ContributorCount >= activeThreshold ? SignalStatus.Active : SignalStatus.Emerging;
        }
    }
}
