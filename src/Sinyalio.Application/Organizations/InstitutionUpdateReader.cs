using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Sinyalio.Dtos.Signals;
using Sinyalio.Entities.Organizations;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Linq;
using Volo.Abp.MultiTenancy;

namespace Sinyalio.Organizations;

/// <summary>Institutions' public statements on a signal, read across organizations; internal notes are never selected.</summary>
public class InstitutionUpdateReader : ITransientDependency
{
    public const int MaxUpdates = 10;

    private readonly IRepository<InstitutionAction, Guid> _actionRepository;
    private readonly IRepository<Organization, Guid> _organizationRepository;
    private readonly IDataFilter _dataFilter;
    private readonly IAsyncQueryableExecuter _asyncExecuter;

    public InstitutionUpdateReader(
        IRepository<InstitutionAction, Guid> actionRepository,
        IRepository<Organization, Guid> organizationRepository,
        IDataFilter dataFilter,
        IAsyncQueryableExecuter asyncExecuter)
    {
        _asyncExecuter = asyncExecuter;
        _actionRepository = actionRepository;
        _organizationRepository = organizationRepository;
        _dataFilter = dataFilter;
    }

    public async Task<List<InstitutionUpdateDto>> GetAsync(Guid signalId, CancellationToken cancellationToken = default)
    {
        using (_dataFilter.Disable<IMultiTenant>())
        {
            var actions = await _asyncExecuter.ToListAsync((await _actionRepository.GetQueryableAsync())
                .Where(a => a.SignalId == signalId)
                .OrderByDescending(a => a.CreationTime)
                .Take(MaxUpdates)
                .Select(a => new { a.TenantId, a.Status, a.PublicSummary, a.CreationTime }), cancellationToken);
                
            var tenantIds = actions.Select(a => a.TenantId).Distinct().ToList();
            var names = (await _organizationRepository.GetListAsync(o => tenantIds.Contains(o.TenantId), cancellationToken: cancellationToken))
                .ToDictionary(o => o.TenantId!.Value, o => o.Name);
            return actions
                .Where(a => a.TenantId is not null && names.ContainsKey(a.TenantId.Value))
                .Select(a => new InstitutionUpdateDto
                {
                    OrganizationName = names[a.TenantId!.Value],
                    Status = a.Status,
                    Summary = a.PublicSummary,
                    CreationTime = a.CreationTime
                })
                .ToList();
        }
    }
}
