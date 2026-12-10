using System;
using System.Text.RegularExpressions;
using Sinyalio.Constants;
using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;

namespace Sinyalio.Entities.Categories;

/// <summary>
/// A kind of problem people report (e.g. lighting → street light). Two levels: a top-level group and its
/// subcategories. The name is not stored: it is the localized text of <see cref="CategoryConstants.NameKey"/>.
/// </summary>
public class Category : AuditedAggregateRoot<Guid>
{
    private static readonly Regex SlugRegex = new(CategoryConstants.SlugPattern, RegexOptions.Compiled);

    public string Slug { get; private set; } = default!;

    public Guid? ParentId { get; private set; }

    /// <summary>Name of the icon the web client draws for it (lucide icon names).</summary>
    public string Icon { get; private set; } = default!;

    public int SortOrder { get; private set; }

    /// <summary>
    /// Reports may point at a home or a person (e.g. noise), so their public location is generalized more broadly.
    /// </summary>
    public bool IsSensitive { get; private set; }

    public bool IsActive { get; private set; }

    protected Category()
    {
    }

    public Category(Guid id, string slug, Guid? parentId, string icon, int sortOrder, bool isSensitive)
        : base(id)
    {
        if (string.IsNullOrEmpty(slug) || slug.Length > CategoryConstants.SlugMaxLength || !SlugRegex.IsMatch(slug))
        {
            throw new BusinessException(ExceptionCodes.Category.InvalidSlug).WithData("slug", slug);
        }

        Slug = slug;
        ParentId = parentId;
        Icon = Check.NotNullOrWhiteSpace(icon, nameof(icon), CategoryConstants.IconMaxLength);
        SortOrder = sortOrder;
        IsSensitive = isSensitive;
        IsActive = true;
    }

    public void Activate() => IsActive = true;

    public void Deactivate() => IsActive = false;
}
