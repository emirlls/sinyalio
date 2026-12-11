namespace Sinyalio.Enums;

/// <summary>Why a person was told something (spec §6.6); the client picks the text and the page by it.</summary>
public enum NotificationType
{
    ReportApproved = 0,
    ReportRejected = 1,
    ReportChangesRequested = 2,
    ReportUnpublished = 3,
    ReportMoved = 4,
    SignalStatusChanged = 5
}
