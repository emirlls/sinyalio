using System;
using NetTopologySuite.Geometries;
using Sinyalio.Constants;
using Sinyalio.Enums;
using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;

namespace Sinyalio.Entities.Areas;

/// <summary>
/// An administrative area (city, district, neighbourhood) with its official boundary, imported from OpenStreetMap.
/// Reports are placed in areas by their location; organizations are given areas to follow.
/// </summary>
public class Area : AuditedAggregateRoot<Guid>
{
    public AreaType Type { get; private set; }

    public string Name { get; private set; } = default!;

    /// <summary><see cref="Name"/> in the form searches use (<see cref="AreaNameNormalizer"/>).</summary>
    public string SearchName { get; private set; } = default!;

    /// <summary>The name with its parents, e.g. "Moda Mahallesi, Kadıköy, İstanbul".</summary>
    public string DisplayPath { get; private set; } = default!;

    /// <summary>Identity in the source data (e.g. <c>osm:r223421</c>); imports match on it.</summary>
    public string ExternalCode { get; private set; } = default!;

    public string CountryCode { get; private set; } = default!;

    public Guid? ParentId { get; private set; }

    public MultiPolygon? Boundary { get; private set; }

    /// <summary>A point inside the area; the public location of reports in sensitive categories.</summary>
    public Point? Center { get; private set; }

    public bool IsActive { get; private set; }

    protected Area()
    {
    }

    public Area(
        Guid id,
        AreaType type,
        string name,
        string externalCode,
        Guid? parentId,
        MultiPolygon? boundary,
        Point? center,
        string displayPath,
        string countryCode = AreaConstants.DefaultCountryCode)
        : base(id)
    {
        Type = type;
        Name = Check.NotNullOrWhiteSpace(name, nameof(name), AreaConstants.NameMaxLength).Trim();
        SearchName = AreaNameNormalizer.Normalize(Name);
        ExternalCode = Check.NotNullOrWhiteSpace(externalCode, nameof(externalCode), AreaConstants.ExternalCodeMaxLength);
        DisplayPath = Check.NotNullOrWhiteSpace(displayPath, nameof(displayPath), AreaConstants.DisplayPathMaxLength);
        CountryCode = Check.Length(countryCode, nameof(countryCode), AreaConstants.CountryCodeLength, AreaConstants.CountryCodeLength)!;
        ParentId = parentId;
        Boundary = boundary;
        Center = center;
        IsActive = true;
    }

    public void Activate() => IsActive = true;

    public void Deactivate() => IsActive = false;
}
