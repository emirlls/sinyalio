using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Sinyalio.Constants;
using Sinyalio.Dtos.Organizations;
using Sinyalio.Entities.Areas;
using Sinyalio.Entities.Organizations;
using Sinyalio.Managers.Organizations;
using Sinyalio.Permissions.Organizations;
using Sinyalio.Repositories.Areas;
using Volo.Abp;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Users;

namespace Sinyalio.Services.Organizations;

[Authorize(OrganizationAreaPermissions.Default)]
public class OrganizationAreaAppService : SinyalioAppService, IOrganizationAreaAppService
{
    private readonly IRepository<OrganizationAreaScope, Guid> _scopeRepository;
    private readonly IAreaRepository _areaRepository;
    private readonly OrganizationAccessManager _accessManager;

    public OrganizationAreaAppService(
        IRepository<OrganizationAreaScope, Guid> scopeRepository,
        IAreaRepository areaRepository,
        OrganizationAccessManager accessManager)
    {
        _scopeRepository = scopeRepository;
        _areaRepository = areaRepository;
        _accessManager = accessManager;
    }

    public virtual async Task<ListResultDto<OrganizationAreaDto>> GetListAsync(CancellationToken cancellationToken = default)
    {
        await _accessManager.EnsureActiveMemberAsync(CurrentUser.GetId(), cancellationToken);
        var scopes = await _scopeRepository.GetListAsync(cancellationToken: cancellationToken);
        var paths = await _areaRepository.GetDisplayPathsAsync(scopes.Select(s => s.AreaId), cancellationToken);
        return new ListResultDto<OrganizationAreaDto>(scopes
            .Select(s => ToDto(s, paths.GetValueOrDefault(s.AreaId, "")))
            .OrderBy(s => s.DisplayPath)
            .ToList());
    }

    [Authorize(OrganizationAreaPermissions.Manage)]
    public virtual async Task<OrganizationAreaDto> AddAsync(AddOrganizationAreaDto input, CancellationToken cancellationToken = default)
    {
        await _accessManager.EnsureActiveMemberAsync(CurrentUser.GetId(), cancellationToken);
        var area = await _areaRepository.FindAsync(input.AreaId, cancellationToken: cancellationToken)
                   ?? throw new EntityNotFoundException(typeof(Area), input.AreaId);
        if (await _scopeRepository.AnyAsync(s => s.AreaId == area.Id, cancellationToken))
        {
            throw new BusinessException(ExceptionCodes.Organization.AreaAlreadyInScope);
        }

        var scope = new OrganizationAreaScope(GuidGenerator.Create(), CurrentTenant.Id!.Value, area.Id);
        await _scopeRepository.InsertAsync(scope, autoSave: true, cancellationToken);
        return ToDto(scope, area.DisplayPath);
    }

    [Authorize(OrganizationAreaPermissions.Manage)]
    public virtual async Task RemoveAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await _accessManager.EnsureActiveMemberAsync(CurrentUser.GetId(), cancellationToken);
        var scope = await _scopeRepository.FindAsync(id, cancellationToken: cancellationToken)
                    ?? throw new EntityNotFoundException(typeof(OrganizationAreaScope), id);
        await _scopeRepository.DeleteAsync(scope, autoSave: true, cancellationToken);
    }

    private static OrganizationAreaDto ToDto(OrganizationAreaScope scope, string displayPath) =>
        new() { Id = scope.Id, AreaId = scope.AreaId, DisplayPath = displayPath };
}
