namespace Sinyalio.Managers.Reports;

/// <summary>Product parameters of reports (configuration section <c>Reports</c>); defaults per REFERENCE_MAPPING §6.</summary>
public class ReportOptions
{
    public const string SectionName = "Reports";

    /// <summary>Width of the grid cell whose centre is shown instead of the real point.</summary>
    public double PublicGridMeters { get; set; } = 150;

    public int MaxAttachments { get; set; } = 4;

    public long MaxAttachmentBytes { get; set; } = 10 * 1024 * 1024;

    /// <summary>Reports one account may submit in 24 hours.</summary>
    public int DailySubmissionLimit { get; set; } = 10;

    /// <summary>How far back an observation may be dated.</summary>
    public int MaxObservedAgeDays { get; set; } = 90;

    /// <summary>Days a rejected report keeps its photos, so the decision can still be reviewed.</summary>
    public int RejectedPhotoRetentionDays { get; set; } = 90;
}
