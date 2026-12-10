using System;
using NetTopologySuite.Geometries;

namespace Sinyalio.Entities.Reports;

/// <summary>
/// Where the problem is: the exact point (never public), the coarser point shown to others, and the smallest area
/// containing the exact point.
/// </summary>
public record ReportPlacement(Point Location, Point PublicLocation, Guid AreaId);
