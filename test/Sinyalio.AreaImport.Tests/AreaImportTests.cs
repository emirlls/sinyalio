using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Shouldly;
using Sinyalio.Enums;
using Xunit;

namespace Sinyalio.AreaImport;

public class AreaImportTests
{
    /// <summary>A 10×10 km-ish square as two ways (the ring split in half), with an optional 2×2 hole.</summary>
    private static string Relation(long id, int level, string name, double x, double y, double size, bool withHole = false, string iso = "")
    {
        string Point(double px, double py) => $"{{\"lat\":{Invariant(py)},\"lon\":{Invariant(px)}}}";
        var first = $"[{Point(x, y)},{Point(x + size, y)},{Point(x + size, y + size)}]";
        var second = $"[{Point(x + size, y + size)},{Point(x, y + size)},{Point(x, y)}]";
        var hole = withHole
            ? $",{{\"type\":\"way\",\"ref\":{id}3,\"role\":\"inner\",\"geometry\":[{Point(x + size * 0.4, y + size * 0.4)},{Point(x + size * 0.6, y + size * 0.4)},{Point(x + size * 0.6, y + size * 0.6)},{Point(x + size * 0.4, y + size * 0.6)},{Point(x + size * 0.4, y + size * 0.4)}]}}"
            : "";
        return $"{{\"type\":\"relation\",\"id\":{id},\"tags\":{{\"admin_level\":\"{level}\",\"name\":\"{name}\",\"boundary\":\"administrative\",\"ISO3166-2\":\"{iso}\"}}," +
               $"\"members\":[{{\"type\":\"node\",\"ref\":1,\"role\":\"admin_centre\",\"lat\":{Invariant(y)},\"lon\":{Invariant(x)}}}," +
               $"{{\"type\":\"way\",\"ref\":{id}1,\"role\":\"outer\",\"geometry\":{first}}}," +
               $"{{\"type\":\"way\",\"ref\":{id}2,\"role\":\"outer\",\"geometry\":{second}}}{hole}]}}";
    }

    private static string Invariant(double value) => value.ToString(CultureInfo.InvariantCulture);

    private static Stream Overpass(params string[] relations) =>
        new MemoryStream(Encoding.UTF8.GetBytes($"{{\"elements\":[{string.Join(',', relations)}]}}"));

    [Fact]
    public void Joins_a_ring_split_across_ways_and_cuts_inner_rings_as_holes()
    {
        var relation = OverpassReader.ReadRelations(Overpass(Relation(7, 6, "İlçe", 30, 39, 0.1, withHole: true))).Single();

        var boundary = BoundaryBuilder.Build(relation, simplifyTolerance: 0)!;

        boundary.ShouldNotBeNull();
        boundary.Area.ShouldBe(0.01 - 0.0004, 1e-9);
        boundary.NumGeometries.ShouldBe(1);
    }

    [Fact]
    public void Places_districts_under_the_city_and_neighbourhoods_under_the_district_covering_them()
    {
        var input = Overpass(
            Relation(1, 4, "Şehir", 30, 39, 1),
            Relation(2, 6, "Doğu", 30.5, 39, 0.5),
            Relation(3, 6, "Batı", 30, 39, 0.5),
            Relation(4, 8, "Moda Mahallesi", 30.6, 39.1, 0.1),
            Relation(5, 8, "Kıyı Mahallesi", 30.1, 39.6, 0.1));

        var areas = AreaTreeBuilder.Build(OverpassReader.ReadRelations(input).ToList());

        areas.Select(a => a.Type).ShouldBe([AreaType.City, AreaType.District, AreaType.District, AreaType.Neighborhood, AreaType.Neighborhood]);
        areas.Single(a => a.Code == "osm:r2").ParentCode.ShouldBe("osm:r1");
        var moda = areas.Single(a => a.Code == "osm:r4");
        moda.ParentCode.ShouldBe("osm:r2");
        moda.DisplayPath.ShouldBe("Moda Mahallesi, Doğu, Şehir");
        moda.Boundary.Covers(moda.Center).ShouldBeTrue();
        // Outside both districts: it falls back to the city rather than being dropped.
        areas.Single(a => a.Code == "osm:r5").ParentCode.ShouldBe("osm:r1");
    }

    [Fact]
    public void Skips_relations_without_a_closed_boundary()
    {
        var open = "{\"type\":\"relation\",\"id\":9,\"tags\":{\"admin_level\":\"8\",\"name\":\"Açık\"},\"members\":[{\"type\":\"way\",\"ref\":91,\"role\":\"outer\",\"geometry\":[{\"lat\":39,\"lon\":30},{\"lat\":39.1,\"lon\":30.1}]}]}";

        var areas = AreaTreeBuilder.Build(OverpassReader.ReadRelations(Overpass(Relation(1, 4, "Şehir", 30, 39, 1), open)).ToList());

        areas.Select(a => a.Code).ShouldBe(["osm:r1"]);
    }

    [Fact]
    public void Keeps_only_the_wanted_cities_and_what_lies_in_them()
    {
        var input = Overpass(
            Relation(1, 4, "Pilot", 30, 39, 1, iso: "TR-26"),
            Relation(2, 4, "Komşu", 31, 39, 1, iso: "TR-03"),
            Relation(3, 6, "İçeride", 30.2, 39.2, 0.5),
            Relation(4, 6, "Komşuda", 31.2, 39.2, 0.5));

        var areas = AreaTreeBuilder.Build(OverpassReader.ReadRelations(input).ToList(), cityCodes: new System.Collections.Generic.HashSet<string> { "TR-26" });

        areas.Select(a => a.Code).ShouldBe(["osm:r1", "osm:r3"]);
    }
}
