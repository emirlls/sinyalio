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

    /// <summary>The most signals one map request returns.</summary>
    public int MaxMapResults { get; set; } = 500;
}
