using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Options;
using Sinyalio.Entities.Categories;
using Sinyalio.Entities.Organizations;
using Sinyalio.Enums;
using Sinyalio.Organizations;
using Sinyalio.Repositories.Areas;
using Sinyalio.Repositories.Signals;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Domain.Services;

namespace Sinyalio.Managers.Organizations;

/// <summary>
/// What the current organization may see of the signals: published ones in its areas (and everything inside them),
/// leaving out sensitive signals too few people stand behind. An organization with no areas sees nothing.
/// </summary>
public class OrganizationScopeProvider : DomainService
{
    private readonly IRepository<OrganizationAreaScope, Guid> _scopeRepository;
    private readonly IAreaRepository _areaRepository;
    private readonly IRepository<Category, Guid> _categoryRepository;
    private readonly ISignalRepository _signalRepository;
    private readonly OrganizationOptions _options;

    public OrganizationScopeProvider(
        IRepository<OrganizationAreaScope, Guid> scopeRepository,
        IAreaRepository areaRepository,
        IRepository<Category, Guid> categoryRepository,
        ISignalRepository signalRepository,
        IOptions<OrganizationOptions> options)
    {
        _scopeRepository = scopeRepository;
        _areaRepository = areaRepository;
        _categoryRepository = categoryRepository;
        _signalRepository = signalRepository;
        _options = options.Value;
    }

    public async Task<SignalQuery> QueryAsync(Guid? categoryId = null, SignalStatus? status = null, DateTime? from = null,
        DateTime? to = null, CancellationToken cancellationToken = default)
    {
        var scopes = await _scopeRepository.GetListAsync(cancellationToken: cancellationToken);
        var areaIds = scopes.Count == 0
            ? []
            : await _areaRepository.GetSelfAndDescendantIdsAsync(scopes.Select(s => s.AreaId).ToList(), cancellationToken);
        var sensitive = (await _categoryRepository.GetListAsync(c => c.IsSensitive, cancellationToken: cancellationToken))
            .Select(c => c.Id).ToList();
        return new SignalQuery(null, categoryId, status is null ? null : [status.Value], from, to, areaIds,
            new SmallSensitiveFilter(sensitive, _options.MinGroupSize));
    }

    /// <summary>Whether the organization may see the signal at all.</summary>
    public async Task<bool> ContainsAsync(Guid signalId, CancellationToken cancellationToken = default)
    {
        var query = await QueryAsync(cancellationToken: cancellationToken);
        return await _signalRepository.CountPublishedAsync(query with { Ids = [signalId] }, cancellationToken) > 0;
    }
}
