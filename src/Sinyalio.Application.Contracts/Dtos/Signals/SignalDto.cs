using System.Collections.Generic;
using System;

namespace Sinyalio.Dtos.Signals;

public class SignalDto : SignalSummaryDto
{
    public string? Summary { get; set; }

    public DateTime? LastCalculatedAt { get; set; }

    /// <summary>Institutions' public statements, newest first.</summary>
    public List<InstitutionUpdateDto> InstitutionUpdates { get; set; } = [];
}
