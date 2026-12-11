using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Sinyalio.Entities.Categories;
using Sinyalio.EntityFrameworkCore;
using Sinyalio.Repositories.Categories;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;

namespace Sinyalio.Repositories.Categories;

public class EfCoreCategoryRepository : EfCoreRepository<ISinyalioDbContext, Category, Guid>, ICategoryRepository
{
    public EfCoreCategoryRepository(IDbContextProvider<ISinyalioDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public async Task<List<Category>> GetActiveListAsync(CancellationToken cancellationToken = default)
    {
        var categories = await GetQueryableAsync();
        return await categories
            .Where(c => c.IsActive
                        && (c.ParentId == null || categories.Any(p => p.Id == c.ParentId && p.IsActive)))
            .OrderBy(c => c.SortOrder)
            .ThenBy(c => c.Slug)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    public async Task<List<Category>> GetAllSortedAsync(CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync())
            .OrderBy(c => c.SortOrder)
            .ThenBy(c => c.Slug)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    public async Task<int> GetMaxSortOrderAsync(Guid? parentId, CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync())
            .Where(c => c.ParentId == parentId)
            .MaxAsync(c => (int?)c.SortOrder, GetCancellationToken(cancellationToken)) ?? 0;
    }

    public async Task<bool> SlugExistsAsync(string slug, CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync()).AnyAsync(c => c.Slug == slug, GetCancellationToken(cancellationToken));
    }
}
