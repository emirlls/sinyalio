using System;
using Sinyalio.Enums;

namespace Sinyalio.Dtos.Signals;

/// <summary>What an institution publicly said it is doing about a signal.</summary>
public class InstitutionUpdateDto
{
    public string OrganizationName { get; set; } = default!;

    public InstitutionStatus Status { get; set; }

    public string Summary { get; set; } = default!;

    public DateTime CreationTime { get; set; }
}
