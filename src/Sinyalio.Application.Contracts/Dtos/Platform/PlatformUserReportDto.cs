using System;
using Sinyalio.Dtos.Reports;

namespace Sinyalio.Dtos.Platform;

/// <summary>One of a user's reports as administrators see it: as its owner sees it, and the signal it is in.</summary>
public class PlatformUserReportDto : MyReportDto
{
    public Guid? SignalId { get; set; }
}
