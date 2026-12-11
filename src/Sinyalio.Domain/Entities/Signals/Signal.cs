using System;
using NetTopologySuite.Geometries;
using Sinyalio.Constants;
using Sinyalio.Enums;
using Sinyalio.Events.Signals;
using Sinyalio.Managers.Signals;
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

    /// <summary>People who said they have the problem too.</summary>
    public int ConfirmationCount { get; private set; }

    /// <summary>People who said the problem is gone.</summary>
    public int ResolvedVoteCount { get; private set; }

    public SignalStatus Status { get; private set; }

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
    }

    /// <summary>
    /// Takes the counters rebuilt from the active reports and the confirmations. With no reports left the signal leaves
    /// the public map but keeps its place. While the status is the community's (emerging, active, resolved) the counts
    /// decide it: enough "resolved" votes outnumbering the people still affected resolve it, otherwise the contributor
    /// threshold makes it active. A change is announced to the signal's followers.
    /// </summary>
    /// <summary>A moderator's wording: a clearer title than the first report's, and an optional summary.</summary>
    public void Describe(string title, string? summary)
    {
        Title = Check.Length(title?.Trim(), nameof(title), SignalConstants.TitleMaxLength, ReportConstants.TitleMinLength)!;
        Summary = string.IsNullOrWhiteSpace(summary)
            ? null
            : Check.Length(summary.Trim(), nameof(summary), SignalConstants.SummaryMaxLength);
    }

    public void Apply(SignalStatistics stats, SignalOptions options, DateTime now)
    {
        LastCalculatedAt = now;
        ReportCount = stats.ReportCount;
        ContributorCount = stats.ContributorCount;
        ConfirmationCount = stats.ConfirmationCount;
        ResolvedVoteCount = stats.ResolvedVoteCount;
        IsPublished = stats.ReportCount > 0;
        if (!IsPublished)
        {
            return;
        }

        FirstObservedAt = stats.FirstObservedAt ?? FirstObservedAt;
        LastObservedAt = stats.LastObservedAt ?? LastObservedAt;
        Center = stats.Center ?? Center;
        AreaId = stats.AreaId ?? AreaId;
        if (Status is SignalStatus.Emerging or SignalStatus.Active or SignalStatus.Resolved)
        {
            ChangeStatus(CommunityStatus(options));
        }
    }

    private SignalStatus CommunityStatus(SignalOptions options)
    {
        if (ResolvedVoteCount >= options.ResolvedVoteThreshold && ResolvedVoteCount > ContributorCount)
        {
            return SignalStatus.Resolved;
        }

        return ContributorCount >= options.ActiveContributorThreshold ? SignalStatus.Active : SignalStatus.Emerging;
    }

    private void ChangeStatus(SignalStatus status)
    {
        if (status == Status)
        {
            return;
        }

        Status = status;
        AddLocalEvent(new SignalStatusChangedEvent(Id, Title, status));
    }
}
