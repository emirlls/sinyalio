using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Sinyalio.Entities.Moderation;
using Volo.Abp.Domain.Repositories;

namespace Sinyalio.Repositories.Moderation;

public interface IReportFlagRepository : IRepository<ReportFlag, Guid>
{
    /// <summary>Which of the reports the person has flagged.</summary>
    Task<HashSet<Guid>> GetFlaggedReportIdsAsync(Guid userId, IEnumerable<Guid> reportIds, CancellationToken cancellationToken = default);
}
