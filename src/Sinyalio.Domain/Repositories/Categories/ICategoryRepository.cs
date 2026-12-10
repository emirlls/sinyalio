using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Sinyalio.Entities.Categories;
using Volo.Abp.Domain.Repositories;

namespace Sinyalio.Repositories.Categories;

public interface ICategoryRepository : IRepository<Category, Guid>
{
    /// <summary>Active categories whose parent (if any) is active too, by sort order.</summary>
    Task<List<Category>> GetActiveListAsync(CancellationToken cancellationToken = default);
}
