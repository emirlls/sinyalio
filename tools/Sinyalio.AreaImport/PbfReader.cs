using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NetTopologySuite.Geometries;
using OsmSharp;
using OsmSharp.Streams;

namespace Sinyalio.AreaImport;

/// <summary>
/// Reads the administrative boundary relations of an OSM PBF extract (e.g. Geofabrik's turkey-latest.osm.pbf) with
/// their ways' coordinates. A PBF holds nodes, then ways, then relations, each by id only, so the file is read three
/// times: the relations, then the ways they use, then the nodes of those ways, keeping only what is needed.
/// </summary>
internal static class PbfReader
{
    private static readonly HashSet<string> AdminLevels = ["4", "6", "8"];

    public static IEnumerable<OsmRelation> ReadRelations(Func<Stream> open)
    {
        var relations = Read(open, OsmGeoType.Relation, g => (Relation)g, IsAdministrativeBoundary);
        var wayIds = relations.SelectMany(r => r.Members.Where(m => m.Type == OsmGeoType.Way).Select(m => m.Id)).ToHashSet();

        var ways = Read(open, OsmGeoType.Way, g => (Way)g, w => wayIds.Contains(w.Id!.Value))
            .ToDictionary(w => w.Id!.Value, w => w.Nodes);
        var nodeIds = ways.Values.SelectMany(n => n).ToHashSet();

        var coordinates = Read(open, OsmGeoType.Node, g => (Node)g, n => nodeIds.Contains(n.Id!.Value))
            .ToDictionary(n => n.Id!.Value, n => new Coordinate(n.Longitude!.Value, n.Latitude!.Value));

        foreach (var relation in relations)
        {
            var relationWays = relation.Members
                .Where(m => m.Type == OsmGeoType.Way && ways.ContainsKey(m.Id))
                .Select(m => new OsmWay(m.Role ?? "", ways[m.Id]
                    .Where(coordinates.ContainsKey)
                    .Select(id => coordinates[id])
                    .ToArray()))
                .ToList();
            var tags = relation.Tags?.ToDictionary(t => t.Key, t => t.Value) ?? new Dictionary<string, string>();
            yield return new OsmRelation(relation.Id!.Value, tags, relationWays);
        }
    }

    private static bool IsAdministrativeBoundary(Relation relation) =>
        relation.Tags is not null
        && relation.Tags.Contains("boundary", "administrative")
        && relation.Tags.TryGetValue("admin_level", out var level)
        && AdminLevels.Contains(level);

    private static List<T> Read<T>(Func<Stream> open, OsmGeoType type, Func<OsmGeo, T> cast, Func<T, bool> keep)
    {
        using var stream = open();
        var source = new PBFOsmStreamSource(stream);
        return source.Where(g => g.Type == type).Select(cast).Where(keep).ToList();
    }
}
