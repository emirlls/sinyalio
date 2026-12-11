using System;
using NetTopologySuite.Geometries;
using Sinyalio.Entities.Reports;
using Sinyalio.Enums;

namespace Sinyalio.Reports;

internal static class ReportTestData
{
    private static readonly GeometryFactory Factory = new(new PrecisionModel(), 4326);

    public static Point Point(double longitude, double latitude) => Factory.CreatePoint(new Coordinate(longitude, latitude));

    public static ReportContent Content(string title = "Sokak lambası yanmıyor") => new(
        title, "Üç gündür akşamları sokak karanlık.", Guid.NewGuid(), null, new DateTime(2026, 12, 9, 20, 0, 0, DateTimeKind.Utc),
        ReportVisibility.Public);

    public static ReportPlacement Placement() => new(Point(30.52, 39.77), Point(30.5205, 39.7705), Guid.NewGuid());

    public static Report Draft() => new(Guid.NewGuid(), Guid.NewGuid(), Content(), Placement());

    public static ReportAttachment Attachment(Guid reportId, string sha = "a") => new(
        Guid.NewGuid(), reportId, $"reports/{Guid.NewGuid():N}", "image/jpeg", 1024, sha.PadRight(64, '0'), 10, 10);
}
