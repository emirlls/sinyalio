namespace Sinyalio.Enums;

/// <summary>The tabs of the moderation queue.</summary>
public enum ModerationQueueView
{
    /// <summary>Reports screening held and reports people flagged; held ones first.</summary>
    NeedsReview = 0,

    /// <summary>Reports screening published within the last days, for a moderator to look over.</summary>
    RecentlyPublished = 1,

    /// <summary>Moderators' decisions, newest first.</summary>
    Decided = 2
}
