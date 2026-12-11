using System;

namespace Sinyalio.Dtos.Signals;

public class SignalAreaStatsInput
{
    /// <summary>The area, with all areas under it; empty for every city.</summary>
    public Guid? AreaId { get; set; }
}
