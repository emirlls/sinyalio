using System;
using System.Threading;
using System.Threading.Tasks;
using Sinyalio.Constants;
using Sinyalio.Entities.Organizations;
using Volo.Abp;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Domain.Services;

namespace Sinyalio.Managers.Organizations;

/// <summary>
/// The organization a request acts in. The tenant the client picks only selects the context: access needs an active
/// membership of that organization as well as the permission, so a removed member loses access at once.
/// </summary>
public class OrganizationAccessManager : DomainService
{
    private readonly IRepository<OrganizationMembership, Guid> _membershipRepository;

    public OrganizationAccessManager(IRepository<OrganizationMembership, Guid> membershipRepository)
    {
        _membershipRepository = membershipRepository;
    }

    /// <returns>The caller's membership of the current organization.</returns>
    public async Task<OrganizationMembership> EnsureActiveMemberAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var tenantId = CurrentTenant.Id ?? throw new BusinessException(ExceptionCodes.Organization.TenantRequired);
        var membership = await _membershipRepository.FirstOrDefaultAsync(m => m.UserId == userId, cancellationToken);
        if (membership is not { IsActive: true } || membership.TenantId != tenantId)
        {
            throw new BusinessException(ExceptionCodes.Organization.MembershipRequired);
        }

        return membership;
    }
}
