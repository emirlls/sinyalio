namespace Sinyalio.Enums;

/// <summary>What the responsible institution says it is doing about a signal (spec §3.4).</summary>
public enum InstitutionStatus
{
    None = 0,
    Acknowledged = 1,
    InProgress = 2,
    Resolved = 3
}
