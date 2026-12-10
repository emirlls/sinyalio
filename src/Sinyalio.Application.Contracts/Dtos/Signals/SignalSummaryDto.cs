using System;
using Sinyalio.Enums;
using Volo.Abp.Application.Dtos;

namespace Sinyalio.Dtos.Signals;

/// <summary>A signal on the map or in the list. The point is a generalized centre, never a report's exact place.</summary>
public class SignalSummaryDto : EntityDto<Guid>
{
    public string Title { get; set; } = default!;

    public Guid CategoryId { get; set; }

    public double Latitude { get; set; }

    public double Longitude { get; set; }

    public string AreaPath { get; set; } = default!;

    public SignalStatus Status { get; set; }

    public InstitutionStatus InstitutionStatus { get; set; }

    public int ReportCount { get; set; }

    public int ContributorCount { get; set; }

    /// <summary>People who said they have the problem too.</summary>
    public int ConfirmationCount { get; set; }

    /// <summary>People who said the problem is gone.</summary>
    public int ResolvedVoteCount { get; set; }

    public DateTime FirstObservedAt { get; set; }

    public DateTime LastObservedAt { get; set; }
}
