using System;
using Volo.Abp.Application.Dtos;

namespace Sinyalio.Dtos.Categories;

/// <summary>A category as administrators keep it: both names, and hidden ones too.</summary>
public class CategoryAdminDto : EntityDto<Guid>
{
    public Guid? ParentId { get; set; }

    public string Slug { get; set; } = default!;

    public string Name { get; set; } = default!;

    public string? NameEn { get; set; }

    public string Icon { get; set; } = default!;

    public bool IsSensitive { get; set; }

    public int SortOrder { get; set; }

    public bool IsActive { get; set; }
}

public class CreateCategoryDto
{
    /// <summary>The top-level category a subcategory goes under; empty for a new top-level one.</summary>
    public Guid? ParentId { get; set; }

    public string Name { get; set; } = default!;

    public string? NameEn { get; set; }

    public string Icon { get; set; } = default!;

    public bool IsSensitive { get; set; }
}

public class UpdateCategoryDto
{
    public string Name { get; set; } = default!;

    public string? NameEn { get; set; }

    public string Icon { get; set; } = default!;

    public bool IsSensitive { get; set; }

    public int SortOrder { get; set; }
}

public class SetCategoryActiveDto
{
    public bool IsActive { get; set; }
}
