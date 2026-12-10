namespace Sinyalio.Enums;

public enum SignalEventType
{
    Created = 0,
    ReportLinked = 1,
    ReportUnlinked = 2,
    ConfirmationSet = 3,
    ConfirmationRemoved = 4,

    /// <summary>An organization recorded what it is doing about the signal.</summary>
    InstitutionStatusChanged = 5
}
