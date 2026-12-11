using System;
using System.Collections.Generic;
using Sinyalio.Enums;

namespace Sinyalio.Dtos.Signals;

/// <summary>
/// What the explore map and list ask for. The box is given whole or not at all. Paging is capped by the server
/// (SignalOptions.MaxMapResults) rather than refused, so a map can always ask for "everything in view".
/// </summary>
public class SignalListInput
{
    public double? MinLatitude { get; set; }

    public double? MinLongitude { get; set; }

    public double? MaxLatitude { get; set; }

    public double? MaxLongitude { get; set; }

    /// <summary>Only signals in this area or any area inside it ("Find your area").</summary>
    public Guid? AreaId { get; set; }

    public Guid? CategoryId { get; set; }

    /// <summary>Any of these community statuses; empty means all.</summary>
    public List<SignalStatus>? Statuses { get; set; }

    /// <summary>Observed on or after.</summary>
    public DateTime? From { get; set; }

    /// <summary>First observed on or before.</summary>
    public DateTime? To { get; set; }

    public int SkipCount { get; set; }

    public int MaxResultCount { get; set; } = 100;
}
