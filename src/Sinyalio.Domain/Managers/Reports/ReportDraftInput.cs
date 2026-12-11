using System;

namespace Sinyalio.Managers.Reports;

/// <summary>What the owner fills in for a draft; the place is a WGS 84 point. Reports are public: the owner does not choose.</summary>
public record ReportDraftInput(
    string Title,
    string Description,
    Guid CategoryId,
    Guid? SubCategoryId,
    DateTime ObservedAt,
    double Latitude,
    double Longitude);
