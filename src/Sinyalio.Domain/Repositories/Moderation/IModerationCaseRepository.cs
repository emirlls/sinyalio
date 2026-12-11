using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Sinyalio.Entities.Moderation;
using Sinyalio.Entities.Reports;
using Volo.Abp.Domain.Repositories;

namespace Sinyalio.Repositories.Moderation;

public interface IModerationCaseRepository : IRepository<ModerationCase, Guid>
{
    Task<ModerationCase?> FindOpenByReportAsync(Guid reportId, CancellationToken cancellationToken = default);

    /// <summary>Every case of a report, newest first.</summary>
    Task<List<ModerationCase>> GetByReportAsync(Guid reportId, CancellationToken cancellationToken = default);

    /// <summary>One page of a queue view, with the reports' attachments.</summary>
    Task<List<ModerationQueueEntry>> GetQueueAsync(ModerationQueueQuery query, int skipCount, int maxResultCount,
        CancellationToken cancellationToken = default);

    Task<long> CountQueueAsync(ModerationQueueQuery query, CancellationToken cancellationToken = default);
}
