namespace Sinyalio.Enums;

public enum ModerationCaseStatus
{
    /// <summary>Waiting for a moderator.</summary>
    Open = 0,

    /// <summary>A moderator decided.</summary>
    Resolved = 1,

    /// <summary>The owner withdrew the report before a decision.</summary>
    Cancelled = 2
}
