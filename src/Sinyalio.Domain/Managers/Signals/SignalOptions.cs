namespace Sinyalio.Managers.Signals;

/// <summary>Product parameters of signals (configuration section <c>Signals</c>); defaults per REFERENCE_MAPPING §6.</summary>
public class SignalOptions
{
    public const string SectionName = "Signals";

    /// <summary>Independent contributors at which an emerging signal becomes active.</summary>
    public int ActiveContributorThreshold { get; set; } = 3;

    /// <summary>"Sorun düzeldi" votes needed, beyond outnumbering the people still affected, to resolve a signal.</summary>
    public int ResolvedVoteThreshold { get; set; } = 3;

    /// <summary>How far from a report a signal may be to be offered for linking.</summary>
    public double CandidateRadiusMeters { get; set; } = 300;

    /// <summary>How recently a signal must have been observed to be offered for linking.</summary>
    public int CandidateWindowDays { get; set; } = 14;

    /// <summary>Weight of nearness in a match score; the three weights add up to 1.</summary>
    public double MatchDistanceWeight { get; set; } = 0.5;

    /// <summary>Weight of how recently the signal was seen.</summary>
    public double MatchRecencyWeight { get; set; } = 0.2;

    /// <summary>Weight of title similarity.</summary>
    public double MatchTextWeight { get; set; } = 0.3;

    /// <summary>A best match scoring at least this is marked as suggested (still a person decides).</summary>
    public double SuggestedMatchScore { get; set; } = 0.75;

    /// <summary>How many of the nearest signals are scored.</summary>
    public int MatchPoolSize { get; set; } = 50;

    /// <summary>The most signals one map request returns.</summary>
    public int MaxMapResults { get; set; } = 500;
}
