using System;
using Sinyalio.Enums;
using Volo.Abp.Application.Dtos;

namespace Sinyalio.Dtos.Areas;

public class AreaDto : EntityDto<Guid>
{
    public Guid? ParentId { get; set; }

    /// <summary>The province the area lies in (itself for a province), so a picker can fill its lists.</summary>
    public Guid? CityId { get; set; }

    public AreaType Type { get; set; }

    public string Name { get; set; } = default!;

    /// <summary>The name with its parents, e.g. "Moda Mahallesi, Kadıköy, İstanbul".</summary>
    public string DisplayPath { get; set; } = default!;

    /// <summary>A point inside the area (WGS 84), where a map centres on it.</summary>
    public double? Latitude { get; set; }

    public double? Longitude { get; set; }

    /// <summary>
    /// The box the boundary spans; a province's centre can be far from its city, so a map shows a whole area by this.
    /// </summary>
    public AreaBoundsDto? Bounds { get; set; }
}
