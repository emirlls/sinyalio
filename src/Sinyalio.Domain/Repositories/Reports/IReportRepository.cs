using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Sinyalio.Entities.Reports;
using Sinyalio.Enums;
using Volo.Abp.Domain.Repositories;

namespace Sinyalio.Repositories.Reports;

public interface IReportRepository : IRepository<Report, Guid>
{
    /// <summary>The report with its attachments when <paramref name="ownerId"/> owns it; otherwise null.</summary>
    Task<Report?> FindOwnedAsync(Guid id, Guid ownerId, CancellationToken cancellationToken = default);

    /// <summary>The owner's reports with their attachments, newest first.</summary>
    Task<List<Report>> GetOwnedListAsync(Guid ownerId, ReportStatus? status, int skipCount, int maxResultCount, CancellationToken cancellationToken = default);

    Task<long> CountOwnedAsync(Guid ownerId, ReportStatus? status, CancellationToken cancellationToken = default);

    /// <summary>Reports the owner submitted since <paramref name="since"/>, withdrawn ones included.</summary>
    /// <summary>How many reports, drafts included, each of the given people has; people with none are left out.</summary>
    Task<Dictionary<Guid, int>> CountByOwnersAsync(IEnumerable<Guid> ownerIds, CancellationToken cancellationToken = default);

    Task<int> CountSubmittedSinceAsync(Guid ownerId, DateTime since, CancellationToken cancellationToken = default);

    /// <summary>Rejected reports, with their photos, whose last rejection or takedown was before <paramref name="rejectedBefore"/>.</summary>
    Task<List<Report>> GetRejectedWithPhotosAsync(DateTime rejectedBefore, int maxCount, CancellationToken cancellationToken = default);
}
