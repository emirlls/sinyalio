using System;
using Sinyalio.Enums;

namespace Sinyalio.Managers.Reports;

/// <summary>What the owner fills in for a draft; the place is a WGS 84 point.</summary>
public record ReportDraftInput(
    string Title,
    string Description,
    Guid CategoryId,
    Guid? SubCategoryId,
    DateTime ObservedAt,
    ReportVisibility Visibility,
    double Latitude,
    double Longitude);
