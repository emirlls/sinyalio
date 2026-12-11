using System;
using Sinyalio.Enums;

namespace Sinyalio.Dtos.Notifications;

/// <param name="SubjectId">The report or signal it is about; the type says which.</param>
public record NotificationDto(
    Guid Id,
    NotificationType Type,
    Guid SubjectId,
    string? Subject,
    Guid? SignalId,
    SignalStatus? SignalStatus,
    bool IsRead,
    DateTime CreationTime
);
