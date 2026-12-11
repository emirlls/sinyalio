using System.Collections.Generic;
using System.Linq;
using NetTopologySuite.Geometries;
using NetTopologySuite.Geometries.Prepared;
using Sinyalio.Data.Areas;
using Sinyalio.Enums;

namespace Sinyalio.AreaImport;

/// <summary>
/// Turns administrative relations into seed areas: OSM admin levels 4/6/8 become city/district/neighbourhood (the
/// levels Türkiye uses), and every area is placed under the smallest area one or two levels up that covers a point
/// inside it. Districts outside every city are dropped: an Overpass area query also returns the neighbouring
/// provinces' districts that touch the border.
/// </summary>
internal static class AreaTreeBuilder
{
    public const double DefaultSimplifyTolerance = 0.0001;

    private static readonly IReadOnlyDictionary<string, AreaType> TypesByAdminLevel = new Dictionary<string, AreaType>
    {
        ["4"] = AreaType.City,
        ["6"] = AreaType.District,
        ["8"] = AreaType.Neighborhood
    };

    private sealed record Candidate(string Code, AreaType Type, string Name, string? IsoCode, MultiPolygon Boundary, Point Center)
    {
        public IPreparedGeometry Prepared { get; } = PreparedGeometryFactory.Prepare(Boundary);
    }

    /// <param name="cityCodes">ISO 3166-2 codes (e.g. TR-26) of the cities to keep; null keeps every city.</param>
    public static List<AreaSeedRecord> Build(
        IReadOnlyList<OsmRelation> relations,
        double simplifyTolerance = DefaultSimplifyTolerance,
        IReadOnlySet<string>? cityCodes = null)
    {
        var candidates = relations
            .GroupBy(r => r.Id).Select(g => g.First())
            .Select(r => ToCandidate(r, simplifyTolerance))
            .OfType<Candidate>()
            .Where(c => c.Type != AreaType.City || cityCodes is null || (c.IsoCode is not null && cityCodes.Contains(c.IsoCode)))
            .OrderBy(c => c.Type).ThenBy(c => c.Name, System.StringComparer.Create(new System.Globalization.CultureInfo("tr-TR"), false))
            .ToList();

        var placed = new Dictionary<string, AreaSeedRecord>();
        var result = new List<AreaSeedRecord>();
        foreach (var candidate in candidates)
        {
            AreaSeedRecord? parent = null;
            if (candidate.Type != AreaType.City)
            {
                parent = FindParent(candidate, candidates, placed);
                if (parent is null)
                {
                    continue;
                }
            }

            var path = parent is null ? candidate.Name : $"{candidate.Name}, {parent.DisplayPath}";
            var record = new AreaSeedRecord(candidate.Code, candidate.Type, candidate.Name, parent?.Code, path,
                candidate.Boundary, candidate.Center);
            placed[record.Code] = record;
            result.Add(record);
        }

        return result;
    }

    private static Candidate? ToCandidate(OsmRelation relation, double simplifyTolerance)
    {
        var name = relation.Tag("name");
        var level = relation.Tag("admin_level");
        if (string.IsNullOrWhiteSpace(name) || level is null || !TypesByAdminLevel.TryGetValue(level, out var type))
        {
            return null;
        }

        var boundary = BoundaryBuilder.Build(relation, simplifyTolerance);
        if (boundary is null)
        {
            return null;
        }

        var center = (Point)boundary.InteriorPoint.Copy();
        center.SRID = boundary.SRID;
        return new Candidate($"osm:r{relation.Id}", type, name.Trim(), relation.Tag("ISO3166-2"), boundary, center);
    }

    /// <summary>The placed area right above (or, failing that, two levels above) that covers the candidate.</summary>
    private static AreaSeedRecord? FindParent(Candidate child, List<Candidate> candidates, Dictionary<string, AreaSeedRecord> placed)
    {
        for (var level = child.Type - 1; level >= AreaType.City; level--)
        {
            var parentLevel = level;
            var match = candidates.FirstOrDefault(c =>
                c.Type == parentLevel && placed.ContainsKey(c.Code) && c.Prepared.Covers(child.Center));
            if (match is not null)
            {
                return placed[match.Code];
            }
        }

        return null;
    }
}
