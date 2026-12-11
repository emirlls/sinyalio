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

    /// <summary>Every category, hidden ones included, by sort order.</summary>
    Task<List<Category>> GetAllSortedAsync(CancellationToken cancellationToken = default);

    /// <summary>The highest sort order among the children of <paramref name="parentId"/> (top level when null); 0 when none.</summary>
    Task<int> GetMaxSortOrderAsync(Guid? parentId, CancellationToken cancellationToken = default);

    Task<bool> SlugExistsAsync(string slug, CancellationToken cancellationToken = default);
}
