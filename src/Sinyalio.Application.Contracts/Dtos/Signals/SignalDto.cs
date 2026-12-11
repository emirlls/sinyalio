using System.Collections.Generic;
using System;

namespace Sinyalio.Dtos.Signals;

public class SignalDto : SignalSummaryDto
{
    public string? Summary { get; set; }

    public DateTime? LastCalculatedAt { get; set; }
}
