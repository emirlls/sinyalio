using System;
using Sinyalio.Enums;

namespace Sinyalio.Dtos.Signals;

/// <summary>The current user's own part in a signal; never anyone else's.</summary>
public class MySignalParticipationDto
{
    public ConfirmationType? Confirmation { get; set; }

    public DateTime? ConfirmedObservedAt { get; set; }

    public bool Following { get; set; }

    /// <summary>One of my reports is in the signal: then the only answer I can give is that it is resolved.</summary>
    public bool IsReporter { get; set; }
}
