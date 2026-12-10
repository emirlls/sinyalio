using System;
using Volo.Abp.Application.Dtos;

namespace Sinyalio.Dtos.Categories;

public class CategoryDto : EntityDto<Guid>
{
    public Guid? ParentId { get; set; }

    public string Slug { get; set; } = default!;

    /// <summary>The name in the request's language.</summary>
    public string DisplayName { get; set; } = default!;

    public string Icon { get; set; } = default!;

    /// <summary>Reports of it are shown with a broader location (the neighbourhood, not the street).</summary>
    public bool IsSensitive { get; set; }

    public int SortOrder { get; set; }
}
