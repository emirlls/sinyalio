using System.Linq;
using Microsoft.EntityFrameworkCore;
using Sinyalio.Entities.Reports;

namespace Sinyalio.Extensions;

/// <summary>Aggregate "details" = its child collections; one place defines what a full aggregate is.</summary>
public static class SinyalioQueryableExtensions
{
    public static IQueryable<Report> IncludeDetails(this IQueryable<Report> query, bool include = true)
    {
        return !include ? query : query.Include(r => r.Attachments);
    }
}
