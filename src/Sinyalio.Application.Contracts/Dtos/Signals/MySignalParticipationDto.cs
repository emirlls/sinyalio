using System;
using Sinyalio.Enums;

namespace Sinyalio.Dtos.Signals;

/// <summary>The current user's own part in a signal; never anyone else's.</summary>
public class MySignalParticipationDto
{
    public ConfirmationType? Confirmation { get; set; }

    public DateTime? ConfirmedObservedAt { get; set; }

    public bool Following { get; set; }
}
