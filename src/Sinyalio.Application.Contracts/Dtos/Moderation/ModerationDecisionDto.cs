using Sinyalio.Enums;

namespace Sinyalio.Dtos.Moderation;

/// <summary>A rejection or a request for changes; the reason and note are shown to the owner.</summary>
public class ModerationDecisionDto
{
    public ModerationReason Reason { get; set; }

    /// <summary>Required when asking for changes or when the reason is Other.</summary>
    public string? Note { get; set; }
}
