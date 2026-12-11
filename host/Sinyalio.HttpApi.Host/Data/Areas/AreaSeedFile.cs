using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text.Json;
using NetTopologySuite.Features;
using NetTopologySuite.Geometries;
using NetTopologySuite.IO.Converters;
using Sinyalio.Enums;

namespace Sinyalio.Data.Areas;

/// <summary>One area of the seed file: its boundary and where it sits in the city → district → neighbourhood tree.</summary>
public record AreaSeedRecord(
    string Code,
    AreaType Type,
    string Name,
    string? ParentCode,
    string DisplayPath,
    MultiPolygon Boundary,
    Point Center);

/// <summary>
/// The area seed file: a gzip-compressed GeoJSON FeatureCollection, parents before children. Written by
/// tools/Sinyalio.AreaImport from OpenStreetMap data, read by <see cref="AreaDataSeedContributor"/>.
/// </summary>
public static class AreaSeedFile
{
    private const string CodeProperty = "code";
    private const string TypeProperty = "type";
    private const string NameProperty = "name";
    private const string ParentProperty = "parent";
    private const string PathProperty = "path";
    private const string CenterProperty = "center";

    private static readonly GeometryFactory Factory = new(new PrecisionModel(), Constants.AreaConstants.Srid);

    private static JsonSerializerOptions CreateOptions()
    {
        var options = new JsonSerializerOptions();
        options.Converters.Add(new GeoJsonConverterFactory(Factory));
        return options;
    }

    public static void Write(Stream destination, IEnumerable<AreaSeedRecord> areas)
    {
        var collection = new FeatureCollection();
        foreach (var area in areas)
        {
            collection.Add(new Feature(area.Boundary, new AttributesTable
            {
                { CodeProperty, area.Code },
                { TypeProperty, area.Type.ToString() },
                { NameProperty, area.Name },
                { ParentProperty, area.ParentCode },
                { PathProperty, area.DisplayPath },
                { CenterProperty, new[] { area.Center.X, area.Center.Y } }
            }));
        }

        using var gzip = new GZipStream(destination, CompressionLevel.SmallestSize, leaveOpen: true);
        JsonSerializer.Serialize(gzip, collection, CreateOptions());
    }

    public static List<AreaSeedRecord> Read(Stream source)
    {
        using var gzip = new GZipStream(source, CompressionMode.Decompress, leaveOpen: true);
        var collection = JsonSerializer.Deserialize<FeatureCollection>(gzip, CreateOptions()) ?? [];
        return collection.Select(ToRecord).ToList();
    }

    private static AreaSeedRecord ToRecord(IFeature feature)
    {
        var attributes = feature.Attributes;
        var center = ((IEnumerable<object>)attributes[CenterProperty]).Select(System.Convert.ToDouble).ToArray();
        var boundary = feature.Geometry switch
        {
            MultiPolygon multi => multi,
            Polygon polygon => Factory.CreateMultiPolygon([polygon]),
            _ => throw new InvalidDataException($"Area {attributes[CodeProperty]} has no polygon boundary.")
        };

        return new AreaSeedRecord(
            (string)attributes[CodeProperty],
            System.Enum.Parse<AreaType>((string)attributes[TypeProperty]),
            (string)attributes[NameProperty],
            attributes[ParentProperty] as string,
            (string)attributes[PathProperty],
            boundary,
            Factory.CreatePoint(new Coordinate(center[0], center[1])));
    }
}
