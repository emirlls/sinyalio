using System;
using NetTopologySuite.Geometries;
using Sinyalio.Constants;

namespace Sinyalio.Managers.Reports;

/// <summary>
/// The point others see for a report: the centre of the square grid cell (about <c>gridMeters</c> wide) holding the real
/// point, so nearby reports neither reveal a door nor can be told apart; for sensitive categories the neighbourhood
/// centre instead (spec §8.2).
/// </summary>
public class LocationGeneralizer
{
    private const double MetresPerDegreeLatitude = 111_320;
    private static readonly GeometryFactory Factory = new(new PrecisionModel(), AreaConstants.Srid);

    private readonly double _gridMeters;

    public LocationGeneralizer(double gridMeters)
    {
        if (gridMeters <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(gridMeters));
        }

        _gridMeters = gridMeters;
    }

    public Point Generalize(Point location, Point? sensitiveCenter)
    {
        if (sensitiveCenter is not null)
        {
            return Factory.CreatePoint(sensitiveCenter.Coordinate.Copy());
        }

        var latitudeStep = _gridMeters / MetresPerDegreeLatitude;
        var latitude = CellCentre(location.Y, latitudeStep);
        // A row of cells shares one width, taken at the row's centre latitude.
        var longitudeStep = _gridMeters / (MetresPerDegreeLatitude * Math.Cos(latitude * Math.PI / 180));
        var longitude = CellCentre(location.X, longitudeStep);
        return Factory.CreatePoint(new Coordinate(longitude, latitude));
    }

    private static double CellCentre(double value, double step) => (Math.Floor(value / step) + 0.5) * step;
}
