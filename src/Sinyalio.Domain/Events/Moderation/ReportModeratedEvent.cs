using System;
using Sinyalio.Enums;

namespace Sinyalio.Events.Moderation;

/// <summary>A moderator decided on a report or moved it; its owner is told.</summary>
/// <param name="SignalId">The signal the report is in now, when it is published.</param>
public record ReportModeratedEvent(Guid ReportId, Guid OwnerId, string Title, NotificationType Type, Guid? SignalId);
