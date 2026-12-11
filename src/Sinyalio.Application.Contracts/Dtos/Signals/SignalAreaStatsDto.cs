using System;
using System.Collections.Generic;

namespace Sinyalio.Dtos.Signals;

/// <summary>An area's published signals in figures, counted over all of them (the map shows at most a page).</summary>
public class SignalAreaStatsDto
{
    public int Total { get; set; }

    public int Open { get; set; }

    public int Resolved { get; set; }

    /// <summary>"The problem is gone" votes on the area's signals.</summary>
    public int ResolvedVotes { get; set; }

    /// <summary>Signals someone confirmed whose last sighting was in the past 7 days.</summary>
    public int ConfirmedThisWeek { get; set; }

    /// <summary>Signals first seen on each of the last 7 days (UTC), oldest first, today last.</summary>
    public int[] NewPerDay { get; set; } = [];

    /// <summary>The three categories with the most signals, most first.</summary>
    public List<CategoryCountDto> TopCategories { get; set; } = [];
}

public class CategoryCountDto
{
    public Guid CategoryId { get; set; }

    public int Count { get; set; }
}
