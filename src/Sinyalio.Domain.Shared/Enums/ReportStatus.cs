namespace Sinyalio.Enums;

/// <summary>Where a report is in its owner's hands.</summary>
public enum ReportStatus
{
    /// <summary>Being written; only the owner sees it.</summary>
    Draft = 0,

    /// <summary>Sent to moderation; its content can no longer change.</summary>
    Submitted = 1,

    /// <summary>Taken back by the owner; never shown again.</summary>
    Withdrawn = 2
}
