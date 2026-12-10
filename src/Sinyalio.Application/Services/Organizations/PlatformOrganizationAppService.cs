using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Sinyalio.Constants;
using Sinyalio.Dtos.Organizations;
using Sinyalio.Entities.Organizations;
using Sinyalio.Enums;
using Sinyalio.Managers.Organizations;
using Sinyalio.Organizations;
using Sinyalio.Permissions.Organizations;
using Volo.Abp;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Data;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Identity;
using Volo.Abp.MultiTenancy;
using Volo.Abp.TenantManagement;

namespace Sinyalio.Services.Organizations;

[Authorize(OrganizationPermissions.Provision)]
public class PlatformOrganizationAppService : SinyalioAppService, IPlatformOrganizationAppService
{
    private readonly ITenantManager _tenantManager;
    private readonly ITenantRepository _tenantRepository;
    private readonly IRepository<Organization, Guid> _organizationRepository;
    private readonly IIdentityUserRepository _userRepository;
    private readonly OrganizationMembershipManager _membershipManager;
    private readonly OrganizationPermissionSync _permissionSync;
    private readonly IDataFilter _dataFilter;

    public PlatformOrganizationAppService(
        ITenantManager tenantManager,
        ITenantRepository tenantRepository,
        IRepository<Organization, Guid> organizationRepository,
        IIdentityUserRepository userRepository,
        OrganizationMembershipManager membershipManager,
        OrganizationPermissionSync permissionSync,
        IDataFilter dataFilter)
    {
        _tenantManager = tenantManager;
        _tenantRepository = tenantRepository;
        _organizationRepository = organizationRepository;
        _userRepository = userRepository;
        _membershipManager = membershipManager;
        _permissionSync = permissionSync;
        _dataFilter = dataFilter;
    }

    public virtual async Task<ListResultDto<OrganizationDto>> GetListAsync(CancellationToken cancellationToken = default)
    {
        using (_dataFilter.Disable<IMultiTenant>())
        {
            var organizations = await _organizationRepository.GetListAsync(cancellationToken: cancellationToken);
            return new ListResultDto<OrganizationDto>(organizations.OrderBy(o => o.Name).Select(ToDto).ToList());
        }
    }

    public virtual async Task<OrganizationDto> CreateAsync(CreateOrganizationDto input, CancellationToken cancellationToken = default)
    {
        var owner = await _userRepository.FindByNormalizedEmailAsync(input.OwnerEmail.Trim().ToUpperInvariant(), cancellationToken: cancellationToken);
        if (owner is not { EmailConfirmed: true })
        {
            throw new BusinessException(ExceptionCodes.Organization.UserNotFound);
        }

        // The tenant's name only has to be unique; people see the organization's own name.
        var tenant = await _tenantManager.CreateAsync($"org-{GuidGenerator.Create():N}");
        await _tenantRepository.InsertAsync(tenant, autoSave: true, cancellationToken);

        using (CurrentTenant.Change(tenant.Id))
        {
            var organization = new Organization(tenant.Id, input.Name, input.Kind);
            await _organizationRepository.InsertAsync(organization, autoSave: true, cancellationToken);
            await _membershipManager.AddAsync(null, owner.Id, OrganizationRole.Owner, cancellationToken);
            await _permissionSync.SyncAsync(owner.Id, OrganizationRole.Owner);
            return ToDto(organization);
        }
    }

    private static OrganizationDto ToDto(Organization organization) =>
        new() { Id = organization.Id, Name = organization.Name, Kind = organization.Kind };
}
