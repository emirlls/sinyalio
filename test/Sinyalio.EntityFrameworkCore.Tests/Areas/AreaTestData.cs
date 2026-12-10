using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using NetTopologySuite.Geometries;
using Sinyalio.Entities.Areas;
using Sinyalio.Enums;

namespace Sinyalio.Areas;

/// <summary>
/// A small made-up city (a province square holding a district square holding a neighbourhood square) placed at a
/// random spot of the Pacific, with a random word in every name, so tests sharing one database never meet.
/// </summary>
public class AreaTestData
{
    private static readonly GeometryFactory Factory = new(new PrecisionModel(), 4326);
    private static readonly Random Random = new();

    public string Token { get; } = RandomWord();
    public double Longitude { get; } = -179 + Random.NextDouble() * 358;
    public double Latitude { get; } = -60 + Random.NextDouble() * 120;

    public Area City { get; }
    public Area District { get; }
    public Area Neighborhood { get; }

    public AreaTestData()
    {
        City = Create(AreaType.City, $"Şehir{Token}", null, 0.30);
        District = Create(AreaType.District, $"Kadıköy{Token}", City, 0.10);
        Neighborhood = Create(AreaType.Neighborhood, $"Moda{Token} Mahallesi", District, 0.03);
    }

    /// <summary>The ids of this data among <paramref name="areas"/>, in their order (other tests share the table).</summary>
    public Guid[] Own(IEnumerable<Area> areas) => areas.Where(a => a.Name.Contains(Token)).Select(a => a.Id).ToArray();

    public Point Inside => Factory.CreatePoint(new Coordinate(Longitude, Latitude));

    /// <summary>Within the city, outside its district.</summary>
    public Point InCityOnly => Factory.CreatePoint(new Coordinate(Longitude + 0.2, Latitude + 0.2));

    public Point Outside => Factory.CreatePoint(new Coordinate(Longitude + 1, Latitude + 1));

    public Area Create(AreaType type, string name, Area? parent, double halfSize)
    {
        var square = Factory.CreatePolygon([
            new(Longitude - halfSize, Latitude - halfSize), new(Longitude + halfSize, Latitude - halfSize),
            new(Longitude + halfSize, Latitude + halfSize), new(Longitude - halfSize, Latitude + halfSize),
            new(Longitude - halfSize, Latitude - halfSize)
        ]);
        var path = parent is null ? name : $"{name}, {parent.DisplayPath}";
        return new Area(Guid.NewGuid(), type, name, $"test:{Guid.NewGuid():N}", parent?.Id,
            Factory.CreateMultiPolygon([square]), Factory.CreatePoint(new Coordinate(Longitude, Latitude)), path);
    }

    public async Task InsertAsync(Func<Area, Task> insert)
    {
        await insert(City);
        await insert(District);
        await insert(Neighborhood);
    }

    private static string RandomWord()
    {
        var letters = new char[8];
        for (var i = 0; i < letters.Length; i++)
        {
            letters[i] = (char)('a' + Random.Next(26));
        }

        return new string(letters);
    }
}
