using System;
using Sinyalio.Enums;

namespace Sinyalio.Events.Signals;

/// <summary>A signal's community status changed; its followers are told.</summary>
public record SignalStatusChangedEvent(Guid SignalId, string Title, SignalStatus Status);
