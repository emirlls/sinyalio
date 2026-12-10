using System;

namespace Sinyalio.Events.Reports;

/// <summary>The owner took a submitted report back.</summary>
public record ReportWithdrawnEvent(Guid ReportId);
