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

    /// <summary>How far a signal may be to match a report of it; null means the platform default.</summary>
    public double? MatchRadiusMeters { get; private set; }

    /// <summary>How recently a signal must have been seen to match; null means the platform default.</summary>
    public int? MatchWindowDays { get; private set; }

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

    /// <summary>Sets this category's own matching range; null keeps the platform default for that part.</summary>
    public void SetMatching(double? radiusMeters, int? windowDays)
    {
        if (radiusMeters is < CategoryConstants.MinMatchRadiusMeters or > CategoryConstants.MaxMatchRadiusMeters ||
            windowDays is < CategoryConstants.MinMatchWindowDays or > CategoryConstants.MaxMatchWindowDays)
        {
            throw new BusinessException(ExceptionCodes.Category.InvalidMatching)
                .WithData("radius", radiusMeters?.ToString() ?? "-")
                .WithData("days", windowDays?.ToString() ?? "-");
        }

        MatchRadiusMeters = radiusMeters;
        MatchWindowDays = windowDays;
    }

    public void Activate() => IsActive = true;

    public void Deactivate() => IsActive = false;
}
