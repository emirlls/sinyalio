using System;

namespace Sinyalio.Managers.Moderation;

/// <summary>Product parameters of moderation (configuration section <c>Moderation</c>).</summary>
public class ModerationOptions
{
    public const string SectionName = "Moderation";

    /// <summary>The most reports one person may submit within <see cref="BurstWindow"/> before the rest wait for a moderator.</summary>
    public int BurstLimit { get; set; } = 5;

    public TimeSpan BurstWindow { get; set; } = TimeSpan.FromHours(1);

    /// <summary>Removals (other than duplicates) after which a person's reports wait for a moderator.</summary>
    public int ProbationThreshold { get; set; } = 3;

    /// <summary>Distinct people whose flags hide a published report until a moderator decides.</summary>
    public int FlagHideThreshold { get; set; } = 3;

    /// <summary>How far back the "recently published" view of the queue reaches.</summary>
    public int RecentlyPublishedDays { get; set; } = 7;
}
