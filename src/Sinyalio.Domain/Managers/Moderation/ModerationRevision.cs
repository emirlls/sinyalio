using System;
using Sinyalio.Enums;

namespace Sinyalio.Managers.Moderation;

/// <summary>A moderator's new decision on a report, whatever was decided before.</summary>
/// <param name="Publish">True publishes the report; false removes it with <paramref name="Reason"/>.</param>
/// <param name="SignalId">The signal a published report joins; null finds the best match or starts a new one.</param>
public sealed record ModerationRevision(bool Publish, ModerationReason? Reason = null, string? Note = null, Guid? SignalId = null);
