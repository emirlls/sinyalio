using System;
using Volo.Abp.Application.Dtos;

namespace Sinyalio.Dtos.Categories;

/// <summary>A category's matching range as it applies now: its own values, or the platform defaults.</summary>
public class CategoryMatchingDto : EntityDto<Guid>
{
    public Guid? ParentId { get; set; }

    public string Slug { get; set; } = default!;

    public string DisplayName { get; set; } = default!;

    public double RadiusMeters { get; set; }

    public int WindowDays { get; set; }

    /// <summary>The category sets at least one of the two itself.</summary>
    public bool HasOverride { get; set; }
}
