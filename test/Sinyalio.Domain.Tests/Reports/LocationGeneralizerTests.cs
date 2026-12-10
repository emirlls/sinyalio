using NetTopologySuite.Geometries;
using Shouldly;
using Sinyalio.Managers.Reports;
using Xunit;

namespace Sinyalio.Reports;

public class LocationGeneralizerTests
{
    private const double MetresPerDegree = 111_320;
    private readonly LocationGeneralizer _generalizer = new(gridMeters: 150);

    [Fact]
    public void Points_in_one_grid_cell_share_one_public_point()
    {
        var first = _generalizer.Generalize(ReportTestData.Point(30.52001, 39.77001), sensitiveCenter: null);
        var second = _generalizer.Generalize(ReportTestData.Point(30.52050, 39.77040), sensitiveCenter: null);

        first.Coordinate.Equals2D(second.Coordinate).ShouldBeTrue();
    }

    [Fact]
    public void The_public_point_is_the_cell_centre_near_the_real_one()
    {
        var real = ReportTestData.Point(29.0275, 40.9876);

        var shown = _generalizer.Generalize(real, sensitiveCenter: null);

        // Half the cell diagonal at most: 150 m × √2 / 2 ≈ 106 m.
        DistanceInMetres(real, shown).ShouldBeLessThan(107);
        shown.Coordinate.Equals2D(real.Coordinate).ShouldBeFalse();
        shown.SRID.ShouldBe(4326);
    }

    [Fact]
    public void A_sensitive_report_shows_only_its_neighbourhood_centre()
    {
        var centre = ReportTestData.Point(30.5, 39.7);

        var shown = _generalizer.Generalize(ReportTestData.Point(30.52, 39.77), centre);

        shown.Coordinate.Equals2D(centre.Coordinate).ShouldBeTrue();
        shown.ShouldNotBeSameAs(centre);
    }

    private static double DistanceInMetres(Point a, Point b)
    {
        var dy = (a.Y - b.Y) * MetresPerDegree;
        var dx = (a.X - b.X) * MetresPerDegree * System.Math.Cos(a.Y * System.Math.PI / 180);
        return System.Math.Sqrt(dx * dx + dy * dy);
    }
}
