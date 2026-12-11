using System;
using Sinyalio.Enums;

namespace Sinyalio.LiveUpdates;

/// <summary>What the browser is told the moment a notification for its user is stored.</summary>
public sealed record LiveEventDto(
    Guid NotificationId,
    NotificationType Type,
    Guid SubjectId,
    string? Subject,
    Guid? SignalId,
    SignalStatus? SignalStatus
);
