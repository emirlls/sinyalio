namespace Sinyalio.RateLimiting;

/// <summary>Names of the request rate limits; the host defines them, controllers opt in with <c>[EnableRateLimiting]</c>.</summary>
public static class RateLimitPolicies
{
    /// <summary>Writes to reports (drafts, photos, submissions) per signed-in user.</summary>
    public const string ReportWrites = "report-writes";
}
