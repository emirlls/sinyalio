namespace Sinyalio.Enums;

/// <summary>What a person says about a signal from their own experience (spec §3.3).</summary>
public enum ConfirmationType
{
    /// <summary>"Ben de yaşıyorum": supports the signal.</summary>
    Experiencing = 0,

    /// <summary>"Sorun devam ediyor": supports the signal.</summary>
    Ongoing = 1,

    /// <summary>"Sorun düzeldi": a vote that the problem is gone.</summary>
    Resolved = 2,

    /// <summary>"Bu konumda yaşamıyorum / deneyimlemedim": recorded, counted nowhere yet.</summary>
    NotExperienced = 3
}
