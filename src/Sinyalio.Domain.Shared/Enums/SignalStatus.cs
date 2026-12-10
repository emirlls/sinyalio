namespace Sinyalio.Enums;

/// <summary>What the community observes about a signal (spec §3.4); kept apart from what an institution says.</summary>
public enum SignalStatus
{
    /// <summary>New, with fewer independent contributors than the threshold.</summary>
    Emerging = 0,
    Active = 1,
    Stabilizing = 2,
    Resolved = 3,
    Monitoring = 4,
    Archived = 5
}
