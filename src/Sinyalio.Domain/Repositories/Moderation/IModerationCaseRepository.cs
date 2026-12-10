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

    /// <summary>
    /// Reports with an open case, longest waiting first, with their attachments. <paramref name="cityId"/> keeps the
    /// reports in that city (the city itself, its districts or their neighbourhoods).
    /// </summary>
    Task<List<Report>> GetQueueAsync(Guid? cityId, Guid? categoryId, int skipCount, int maxResultCount, CancellationToken cancellationToken = default);

    Task<long> CountQueueAsync(Guid? cityId, Guid? categoryId, CancellationToken cancellationToken = default);
}
