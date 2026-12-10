using System.Collections.Generic;
using System.Linq;
using NetTopologySuite.Geometries;
using NetTopologySuite.Operation.Polygonize;
using NetTopologySuite.Operation.Union;
using NetTopologySuite.Simplify;
using Sinyalio.Constants;

namespace Sinyalio.AreaImport;

/// <summary>
/// Assembles the boundary of a relation from its ways: the outer ways joined into rings, the inner ways cut out as
/// holes, then simplified so the seed stays small (topology-preserving, so rings never cross).
/// </summary>
internal static class BoundaryBuilder
{
    public static readonly GeometryFactory Factory = new(new PrecisionModel(), AreaConstants.Srid);

    /// <returns>The boundary, or null when the ways do not close into any ring.</returns>
    public static MultiPolygon? Build(OsmRelation relation, double simplifyTolerance)
    {
        var outer = Polygonize(relation.Ways.Where(w => w.Role != "inner"));
        if (outer is null)
        {
            return null;
        }

        var inner = Polygonize(relation.Ways.Where(w => w.Role == "inner"));
        var shape = inner is null ? outer : outer.Difference(inner);
        if (simplifyTolerance > 0)
        {
            shape = TopologyPreservingSimplifier.Simplify(shape, simplifyTolerance);
        }

        return ToMultiPolygon(shape);
    }

    private static Geometry? Polygonize(IEnumerable<OsmWay> ways)
    {
        var polygonizer = new Polygonizer();
        foreach (var way in ways.Where(w => w.Coordinates.Length >= 2))
        {
            polygonizer.Add(Factory.CreateLineString(way.Coordinates));
        }

        var polygons = polygonizer.GetPolygons();
        return polygons.Count == 0 ? null : UnaryUnionOp.Union(polygons);
    }

    private static MultiPolygon? ToMultiPolygon(Geometry geometry)
    {
        var polygons = Enumerable.Range(0, geometry.NumGeometries)
            .Select(geometry.GetGeometryN)
            .OfType<Polygon>()
            .Where(p => !p.IsEmpty)
            .ToArray();
        return polygons.Length == 0 ? null : Factory.CreateMultiPolygon(polygons);
    }
}
