namespace Sinyalio.Platform;

public class PlatformOptions
{
    public const string SectionName = "Platform";

    /// <summary>A file the backup job writes after each successful backup; its time is shown on the dashboard.</summary>
    public string? BackupStampPath { get; set; }
}
