using System;
using Sinyalio.Enums;
using Volo.Abp.Application.Dtos;

namespace Sinyalio.Dtos.Organizations;

public class RecordInstitutionActionDto
{
    public InstitutionStatus Status { get; set; }

    /// <summary>Shown on the signal to everyone.</summary>
    public string PublicSummary { get; set; } = default!;

    /// <summary>Seen only inside the organization.</summary>
    public string? InternalNote { get; set; }
}

/// <summary>An action as its own organization sees it.</summary>
public class InstitutionActionDto : EntityDto<Guid>
{
    public Guid SignalId { get; set; }

    public InstitutionStatus Status { get; set; }

    public string PublicSummary { get; set; } = default!;

    public string? InternalNote { get; set; }

    public string? RecordedBy { get; set; }

    public DateTime CreationTime { get; set; }
}
