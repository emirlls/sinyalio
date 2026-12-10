using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Sinyalio.Data.Areas;
using Sinyalio.Enums;

namespace Sinyalio.AreaImport;

/// <summary>
/// Usage: dotnet run --project tools/Sinyalio.AreaImport -- &lt;output.geojson.gz&gt; &lt;input&gt;... [--cities TR-26,TR-34]
/// Inputs are OSM PBF extracts (*.pbf, e.g. Geofabrik's turkey-latest.osm.pbf) or Overpass JSON answers
/// (tools/osm/fetch-boundaries.sh). --cities keeps only those provinces (ISO 3166-2) and what lies in them.
/// </summary>
internal static class Program
{
    private const string CitiesOption = "--cities";

    private static int Main(string[] args)
    {
        var cityIndex = Array.IndexOf(args, CitiesOption);
        IReadOnlySet<string>? cityCodes = null;
        var arguments = args.ToList();
        if (cityIndex >= 0 && cityIndex + 1 < args.Length)
        {
            cityCodes = args[cityIndex + 1].Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToHashSet();
            arguments.RemoveRange(cityIndex, 2);
        }

        if (arguments.Count < 2)
        {
            Console.Error.WriteLine("Usage: Sinyalio.AreaImport <output.geojson.gz> <input.pbf|overpass.json>... [--cities TR-26,TR-34]");
            return 1;
        }

        var relations = arguments.Skip(1).SelectMany(ReadRelations).ToList();
        var areas = AreaTreeBuilder.Build(relations, cityCodes: cityCodes);
        using (var output = File.Create(arguments[0]))
        {
            AreaSeedFile.Write(output, areas);
        }

        foreach (var type in Enum.GetValues<AreaType>())
        {
            Console.WriteLine($"{type}: {areas.Count(a => a.Type == type)}");
        }

        Console.WriteLine($"Wrote {areas.Count} areas ({new FileInfo(arguments[0]).Length / 1024} KiB) to {arguments[0]}.");
        return 0;
    }

    private static List<OsmRelation> ReadRelations(string path)
    {
        if (path.EndsWith(".pbf", StringComparison.OrdinalIgnoreCase))
        {
            return PbfReader.ReadRelations(() => File.OpenRead(path)).ToList();
        }

        using var input = File.OpenRead(path);
        return OverpassReader.ReadRelations(input).ToList();
    }
}
