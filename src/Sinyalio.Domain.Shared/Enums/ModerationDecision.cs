namespace Sinyalio.Enums;

public enum ModerationDecision
{
    Approved = 0,
    Rejected = 1,
    ChangesRequested = 2,

    /// <summary>Screening found nothing to hold, so the report was published without a moderator.</summary>
    AutoPublished = 3
}
