using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Sinyalio.Entities.Moderation;
using Sinyalio.EntityFrameworkCore;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;

namespace Sinyalio.Repositories.Moderation;

public class EfCoreReportFlagRepository : EfCoreRepository<ISinyalioDbContext, ReportFlag, Guid>, IReportFlagRepository
{
    public EfCoreReportFlagRepository(IDbContextProvider<ISinyalioDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public async Task<HashSet<Guid>> GetFlaggedReportIdsAsync(Guid userId, IEnumerable<Guid> reportIds,
        CancellationToken cancellationToken = default)
    {
        var ids = reportIds.ToList();
        var flagged = await (await GetQueryableAsync())
            .Where(f => f.UserId == userId && ids.Contains(f.ReportId))
            .Select(f => f.ReportId)
            .ToListAsync(GetCancellationToken(cancellationToken));
        return flagged.ToHashSet();
    }
}
