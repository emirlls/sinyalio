using System;
using Sinyalio.Enums;

namespace Sinyalio.Entities.Reports;

/// <summary>What the owner says: the problem, its category, when they saw it and who may read it.</summary>
public record ReportContent(
    string Title,
    string Description,
    Guid CategoryId,
    Guid? SubCategoryId,
    DateTime ObservedAt,
    ReportVisibility Visibility);
