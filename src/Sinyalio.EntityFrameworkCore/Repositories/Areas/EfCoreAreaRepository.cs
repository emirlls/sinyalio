using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using NetTopologySuite.Geometries;
using Sinyalio.Entities.Areas;
using Sinyalio.EntityFrameworkCore;
using Sinyalio.Enums;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;

namespace Sinyalio.Repositories.Areas;

public class EfCoreAreaRepository : EfCoreRepository<ISinyalioDbContext, Area, Guid>, IAreaRepository
{
    public EfCoreAreaRepository(IDbContextProvider<ISinyalioDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public async Task<List<Area>> SearchAsync(
        string normalizedText,
        AreaType? type,
        int maxResultCount,
        CancellationToken cancellationToken = default)
    {
        var pattern = $"%{EscapeLike(normalizedText)}%";
        var prefix = $"{EscapeLike(normalizedText)}%";
        return await (await GetQueryableAsync())
            .Where(a => a.IsActive && EF.Functions.Like(a.SearchName, pattern))
            .Where(a => type == null || a.Type == type)
            .OrderBy(a => EF.Functions.Like(a.SearchName, prefix) ? 0 : 1)
            .ThenBy(a => a.Type)
            .ThenBy(a => a.SearchName)
            .Take(maxResultCount)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    public async Task<List<Guid>> GetSelfAndDescendantIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default)
    {
        var queryable = await GetQueryableAsync();
        var found = ids.ToHashSet();
        var level = ids.ToList();
        // City, district, neighbourhood: a few levels, one query each.
        while (level.Count > 0)
        {
            var parents = level;
            level = (await queryable
                    .Where(a => a.ParentId != null && parents.Contains(a.ParentId.Value))
                    .Select(a => a.Id)
                    .ToListAsync(GetCancellationToken(cancellationToken)))
                .Where(found.Add)
                .ToList();
        }

        return found.ToList();
    }

    public async Task<List<Area>> GetChildrenAsync(Guid? parentId, CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync())
            .Where(a => a.IsActive && a.ParentId == parentId)
            .OrderBy(a => a.SearchName)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    public async Task<Dictionary<Guid, string>> GetDisplayPathsAsync(IEnumerable<Guid> ids, CancellationToken cancellationToken = default)
    {
        var wanted = ids.Distinct().ToList();
        return await (await GetQueryableAsync())
            .Where(a => wanted.Contains(a.Id))
            .Select(a => new { a.Id, a.DisplayPath })
            .ToDictionaryAsync(a => a.Id, a => a.DisplayPath, GetCancellationToken(cancellationToken));
    }

    public async Task<Dictionary<Guid, Guid?>> GetParentIdsAsync(IEnumerable<Guid> ids, CancellationToken cancellationToken = default)
    {
        var wanted = ids.Distinct().ToList();
        return await (await GetQueryableAsync())
            .Where(a => wanted.Contains(a.Id))
            .Select(a => new { a.Id, a.ParentId })
            .ToDictionaryAsync(a => a.Id, a => a.ParentId, GetCancellationToken(cancellationToken));
    }

    public async Task<Dictionary<string, Guid>> GetIdsByExternalCodeAsync(CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync())
            .Select(a => new { a.ExternalCode, a.Id })
            .ToDictionaryAsync(a => a.ExternalCode, a => a.Id, GetCancellationToken(cancellationToken));
    }

    public async Task<List<Area>> GetContainingAsync(Point point, CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync())
            .Where(a => a.IsActive && a.Boundary != null && a.Boundary.Covers(point))
            .OrderByDescending(a => a.Type)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    /// <summary>The search text is literal: LIKE wildcards in it are matched as themselves.</summary>
    private static string EscapeLike(string text) =>
        text.Replace(@"\", @"\\").Replace("%", @"\%").Replace("_", @"\_");
}
