namespace Sinyalio.RateLimiting;

/// <summary>Names of the request rate limits; the host defines them, controllers opt in with <c>[EnableRateLimiting]</c>.</summary>
public static class RateLimitPolicies
{
    /// <summary>Writes to reports (drafts, photos, submissions) per signed-in user.</summary>
    public const string ReportWrites = "report-writes";

    /// <summary>Answers, follows and flags on signals per signed-in user, so one account cannot sway a signal by flooding.</summary>
    public const string ParticipationWrites = "participation-writes";
}
