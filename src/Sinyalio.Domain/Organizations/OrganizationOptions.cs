namespace Sinyalio.Organizations;

public class OrganizationOptions
{
    /// <summary>Fewer distinct people than this behind a number and it is not shown (product spec §13.4).</summary>
    public int MinGroupSize { get; set; } = 5;

    public int TrendWeeks { get; set; } = 12;

    public int MaxExportRows { get; set; } = 5000;
}
