namespace Sinyalio.Enums;

/// <summary>How the statuses group for people: still a problem, or gone.</summary>
public static class SignalStatuses
{
    public static readonly SignalStatus[] Open = [SignalStatus.Emerging, SignalStatus.Active, SignalStatus.Stabilizing];

    public static readonly SignalStatus[] Resolved = [SignalStatus.Resolved, SignalStatus.Monitoring];
}
