using System;

namespace Sinyalio.Managers.Signals.Matching;

/// <summary>
/// How well a signal fits a report (spec §7.1): nearer, more recently seen and with a similar title is better. A
/// weighted sum of three parts between 0 and 1, so a moderator can be told why a signal was suggested.
/// </summary>
public static class MatchScorer
{
    public static double Score(double distanceMeters, double radiusMeters, double daysSinceLastSeen, int windowDays,
        double textSimilarity, SignalOptions options)
    {
        var nearness = 1 - Clamp(distanceMeters / radiusMeters);
        var recency = 1 - Clamp(daysSinceLastSeen / windowDays);
        return options.MatchDistanceWeight * nearness
               + options.MatchRecencyWeight * recency
               + options.MatchTextWeight * Clamp(textSimilarity);
    }

    private static double Clamp(double value) => Math.Clamp(value, 0, 1);
}
