using System;

namespace Sinyalio.Events.Reports;

/// <summary>A report was sent to moderation (first time or after changes the moderator asked for).</summary>
public record ReportSubmittedEvent(Guid ReportId);
