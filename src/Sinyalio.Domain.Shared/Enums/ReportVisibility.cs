namespace Sinyalio.Enums;

/// <summary>The owner's privacy choice for an approved report.</summary>
public enum ReportVisibility
{
    /// <summary>Title and description are shown with the signal, without the owner's identity.</summary>
    Public = 0,

    /// <summary>Only counted in the signal; its text is never shown.</summary>
    Private = 1
}
