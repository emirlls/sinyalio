using Sinyalio.Enums;

namespace Sinyalio.Dtos.Signals;

/// <summary>A citizen's flag on a published report; moderators see the reason and note.</summary>
public class FlagReportDto
{
    public FlagReason Reason { get; set; }

    public string? Note { get; set; }
}
