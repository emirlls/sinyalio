using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Sinyalio.Dtos.Organizations;
using Sinyalio.Entities.Organizations;
using Sinyalio.Permissions.Organizations;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Data;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Users;

namespace Sinyalio.Services.Organizations;

[Authorize(OrganizationPermissions.Default)]
public class MyOrganizationAppService : SinyalioAppService, IMyOrganizationAppService
{
    private readonly IRepository<OrganizationMembership, Guid> _membershipRepository;
    private readonly IRepository<Organization, Guid> _organizationRepository;
    private readonly IDataFilter _dataFilter;

    public MyOrganizationAppService(
        IRepository<OrganizationMembership, Guid> membershipRepository,
        IRepository<Organization, Guid> organizationRepository,
        IDataFilter dataFilter)
    {
        _membershipRepository = membershipRepository;
        _organizationRepository = organizationRepository;
        _dataFilter = dataFilter;
    }

    public virtual async Task<ListResultDto<MyOrganizationDto>> GetListAsync(CancellationToken cancellationToken = default)
    {
        var userId = CurrentUser.GetId();
        // Memberships live in their tenants; this one question looks across them, for the caller's own only.
        using (_dataFilter.Disable<IMultiTenant>())
        {
            var memberships = await _membershipRepository.GetListAsync(m => m.UserId == userId && m.IsActive, cancellationToken: cancellationToken);
            var tenantIds = memberships.Select(m => m.TenantId).ToList();
            var organizations = await _organizationRepository.GetListAsync(o => tenantIds.Contains(o.TenantId), cancellationToken: cancellationToken);
            return new ListResultDto<MyOrganizationDto>(organizations.OrderBy(o => o.Name).Select(o => new MyOrganizationDto
            {
                Id = o.Id,
                Name = o.Name,
                Kind = o.Kind,
                Role = memberships.First(m => m.TenantId == o.TenantId).Role
            }).ToList());
        }
    }
}
