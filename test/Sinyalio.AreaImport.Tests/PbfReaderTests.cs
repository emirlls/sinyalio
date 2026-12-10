using System.IO;
using System.Linq;
using OsmSharp;
using OsmSharp.Streams;
using OsmSharp.Tags;
using Shouldly;
using Xunit;

namespace Sinyalio.AreaImport;

public class PbfReaderTests
{
    private static byte[] WritePbf()
    {
        using var stream = new MemoryStream();
        var target = new PBFOsmStreamTarget(stream);
        target.Initialize();
        target.AddNode(new Node { Id = 1, Latitude = 39, Longitude = 30, Version = 1 });
        target.AddNode(new Node { Id = 2, Latitude = 39, Longitude = 31, Version = 1 });
        target.AddNode(new Node { Id = 3, Latitude = 40, Longitude = 31, Version = 1 });
        target.AddNode(new Node { Id = 4, Latitude = 50, Longitude = 50, Version = 1 });
        target.AddWay(new Way { Id = 10, Nodes = [1, 2, 3, 1], Version = 1, Tags = new TagsCollection() });
        target.AddWay(new Way { Id = 11, Nodes = [4, 4], Version = 1, Tags = new TagsCollection() });
        target.AddRelation(new Relation
        {
            Id = 100, Version = 1,
            Tags = new TagsCollection(new Tag("boundary", "administrative"), new Tag("admin_level", "6"), new Tag("name", "İlçe")),
            Members = [new RelationMember(10, "outer", OsmGeoType.Way), new RelationMember(1, "admin_centre", OsmGeoType.Node)]
        });
        target.AddRelation(new Relation
        {
            Id = 101, Version = 1,
            Tags = new TagsCollection(new Tag("boundary", "administrative"), new Tag("admin_level", "2"), new Tag("name", "Ülke")),
            Members = [new RelationMember(11, "outer", OsmGeoType.Way)]
        });
        target.Flush();
        return stream.ToArray();
    }

    [Fact]
    public void Reads_the_administrative_relations_of_the_wanted_levels_with_their_way_coordinates()
    {
        var bytes = WritePbf();

        var relations = PbfReader.ReadRelations(() => new MemoryStream(bytes)).ToList();

        var relation = relations.ShouldHaveSingleItem();
        relation.Id.ShouldBe(100);
        relation.Tag("name").ShouldBe("İlçe");
        var way = relation.Ways.ShouldHaveSingleItem();
        way.Role.ShouldBe("outer");
        // PBF keeps coordinates in steps of 1e-7 degrees.
        var expected = new[] { (30d, 39d), (31d, 39d), (31d, 40d), (30d, 39d) };
        way.Coordinates.Length.ShouldBe(expected.Length);
        for (var i = 0; i < expected.Length; i++)
        {
            way.Coordinates[i].X.ShouldBe(expected[i].Item1, 1e-6);
            way.Coordinates[i].Y.ShouldBe(expected[i].Item2, 1e-6);
        }
    }
}
