namespace Sinyalio.Dtos.Me;

/// <summary>A person's own activity at a glance (product spec §11.2 "Genel bakış").</summary>
public class MyOverviewDto
{
    public int DraftCount { get; set; }

    /// <summary>Sent and waiting for a moderator.</summary>
    public int InReviewCount { get; set; }

    public int PublishedCount { get; set; }

    public int FollowingCount { get; set; }

    public int ConfirmationCount { get; set; }
}
