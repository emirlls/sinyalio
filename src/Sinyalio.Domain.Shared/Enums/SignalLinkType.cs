namespace Sinyalio.Enums;

/// <summary>How a report came to belong to a signal.</summary>
public enum SignalLinkType
{
    /// <summary>A moderator chose the signal.</summary>
    Manual = 0,

    /// <summary>A moderator accepted a matching suggestion.</summary>
    Suggested = 1,

    /// <summary>Linked by the matcher above its confidence threshold.</summary>
    Automatic = 2
}
