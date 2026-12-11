using System;
using System.Text.RegularExpressions;
using Sinyalio.Constants;
using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;

namespace Sinyalio.Entities.Categories;

/// <summary>
/// A kind of problem people report (e.g. lighting → street light). Two levels: a top-level group and its
/// subcategories. Administrators name it in Turkish and, optionally, in English.
/// </summary>
public class Category : AuditedAggregateRoot<Guid>
{
    private static readonly Regex SlugRegex = new(CategoryConstants.SlugPattern, RegexOptions.Compiled);

    public string Slug { get; private set; } = default!;

    public Guid? ParentId { get; private set; }

    public string Name { get; private set; } = default!;

    /// <summary>The English name; without one, English readers see the Turkish name.</summary>
    public string? NameEn { get; private set; }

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

    public Category(Guid id, string slug, Guid? parentId, string icon, int sortOrder, bool isSensitive, string name, string? nameEn)
        : base(id)
    {
        if (string.IsNullOrEmpty(slug) || slug.Length > CategoryConstants.SlugMaxLength || !SlugRegex.IsMatch(slug))
        {
            throw new BusinessException(ExceptionCodes.Category.InvalidSlug).WithData("slug", slug);
        }

        Slug = slug;
        ParentId = parentId;
        IsActive = true;
        Describe(name, nameEn, icon, isSensitive, sortOrder);
    }

    /// <summary>Everything an administrator may change; the slug and the parent stay, as reports rely on them.</summary>
    public void Describe(string name, string? nameEn, string icon, bool isSensitive, int sortOrder)
    {
        Name = Check.NotNullOrWhiteSpace(name, nameof(name), CategoryConstants.NameMaxLength).Trim();
        NameEn = string.IsNullOrWhiteSpace(nameEn) ? null : Check.Length(nameEn.Trim(), nameof(nameEn), CategoryConstants.NameMaxLength);
        Icon = Check.NotNullOrWhiteSpace(icon, nameof(icon), CategoryConstants.IconMaxLength);
        IsSensitive = isSensitive;
        SortOrder = sortOrder;
    }

    /// <summary>The name for a reader of <paramref name="language"/> (a two-letter code).</summary>
    public string NameIn(string language) => language == "en" && NameEn is not null ? NameEn : Name;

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
