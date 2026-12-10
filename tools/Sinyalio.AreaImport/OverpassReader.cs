using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using NetTopologySuite.Geometries;

namespace Sinyalio.AreaImport;

/// <summary>A boundary way of a relation, with its coordinates (Overpass <c>out geom</c>).</summary>
internal record OsmWay(string Role, Coordinate[] Coordinates);

internal record OsmRelation(long Id, IReadOnlyDictionary<string, string> Tags, IReadOnlyList<OsmWay> Ways)
{
    public string? Tag(string key) => Tags.TryGetValue(key, out var value) ? value : null;
}

/// <summary>Reads the relations of an Overpass JSON answer; nodes and other members are ignored.</summary>
internal static class OverpassReader
{
    public static IEnumerable<OsmRelation> ReadRelations(Stream source)
    {
        using var document = JsonDocument.Parse(source);
        foreach (var element in document.RootElement.GetProperty("elements").EnumerateArray())
        {
            if (element.GetProperty("type").GetString() != "relation")
            {
                continue;
            }

            var tags = element.TryGetProperty("tags", out var tagElement)
                ? tagElement.EnumerateObject().ToDictionary(p => p.Name, p => p.Value.GetString() ?? "")
                : new Dictionary<string, string>();
            var ways = element.TryGetProperty("members", out var members)
                ? members.EnumerateArray().Where(IsWayWithGeometry).Select(ToWay).ToList()
                : [];
            yield return new OsmRelation(element.GetProperty("id").GetInt64(), tags, ways);
        }
    }

    private static bool IsWayWithGeometry(JsonElement member) =>
        member.GetProperty("type").GetString() == "way" && member.TryGetProperty("geometry", out _);

    private static OsmWay ToWay(JsonElement member)
    {
        var coordinates = member.GetProperty("geometry").EnumerateArray()
            .Where(p => p.ValueKind == JsonValueKind.Object)
            .Select(p => new Coordinate(p.GetProperty("lon").GetDouble(), p.GetProperty("lat").GetDouble()))
            .ToArray();
        return new OsmWay(member.TryGetProperty("role", out var role) ? role.GetString() ?? "" : "", coordinates);
    }
}
