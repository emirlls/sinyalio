using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Sinyalio.Repositories.Platform;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Identity;
using Volo.Abp.Linq;

namespace Sinyalio.Services.Platform;

/// <summary>
/// Sign-ups per day. Users belong to the identity module, which the Sinyalio data layer does not reference, so the
/// count is composed here over the identity repository and still aggregated by the database.
/// </summary>
public class NewUserStatistics : ITransientDependency
{
    private readonly IRepository<IdentityUser, Guid> _userRepository;
    private readonly IAsyncQueryableExecuter _executer;

    public NewUserStatistics(IRepository<IdentityUser, Guid> userRepository, IAsyncQueryableExecuter executer)
    {
        _userRepository = userRepository;
        _executer = executer;
    }

    public virtual async Task<List<DayCount>> GetPerDayAsync(DateTime from, DateTime to, CancellationToken cancellationToken = default)
    {
        var users = await _userRepository.GetQueryableAsync();
        return await _executer.ToListAsync(users
            .Where(u => u.CreationTime >= from && u.CreationTime < to)
            .GroupBy(u => u.CreationTime.Date)
            .Select(g => new DayCount(g.Key, g.Count())), cancellationToken);
    }
}
