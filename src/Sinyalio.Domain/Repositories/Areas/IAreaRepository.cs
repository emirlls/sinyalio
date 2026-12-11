using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using NetTopologySuite.Geometries;
using Sinyalio.Entities.Areas;
using Sinyalio.Enums;
using Volo.Abp.Domain.Repositories;

namespace Sinyalio.Repositories.Areas;

public interface IAreaRepository : IRepository<Area, Guid>
{
    /// <summary>
    /// Active areas whose name contains <paramref name="normalizedText"/> (already <see cref="AreaNameNormalizer"/>d):
    /// names starting with it first, then larger areas first, then by name.
    /// </summary>
    Task<List<Area>> SearchAsync(string normalizedText, AreaType? type, int maxResultCount, CancellationToken cancellationToken = default);

    /// <summary>Active areas directly under <paramref name="parentId"/> (the cities when null), by name.</summary>
    Task<List<Area>> GetChildrenAsync(Guid? parentId, CancellationToken cancellationToken = default);

    /// <summary>Display paths of the given areas by id, without loading boundaries.</summary>
    Task<Dictionary<Guid, string>> GetDisplayPathsAsync(IEnumerable<Guid> ids, CancellationToken cancellationToken = default);

    /// <summary>Parents of the given areas by id, without loading boundaries.</summary>
    Task<Dictionary<Guid, Guid?>> GetParentIdsAsync(IEnumerable<Guid> ids, CancellationToken cancellationToken = default);

    /// <summary>The id of every area (active or not) by its external code, without loading boundaries.</summary>
    Task<Dictionary<string, Guid>> GetIdsByExternalCodeAsync(CancellationToken cancellationToken = default);

    /// <summary>Active areas whose boundary covers the point, the smallest (neighbourhood) first.</summary>
    /// <summary>The given areas and every area inside them, at any depth.</summary>
    Task<List<Guid>> GetSelfAndDescendantIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default);

    Task<List<Area>> GetContainingAsync(Point point, CancellationToken cancellationToken = default);
}
