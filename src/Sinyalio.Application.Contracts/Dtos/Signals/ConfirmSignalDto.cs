using System;
using Sinyalio.Enums;

namespace Sinyalio.Dtos.Signals;

public class ConfirmSignalDto
{
    public ConfirmationType Type { get; set; }

    /// <summary>Kept private: unmoderated text is never shown publicly.</summary>
    public string? Comment { get; set; }

    /// <summary>When the person saw it; empty means now.</summary>
    public DateTime? ObservedAt { get; set; }
}
