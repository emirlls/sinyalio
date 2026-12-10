using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Sinyalio.Constants;
using Sinyalio.Entities.Organizations;
using Sinyalio.Enums;
using Volo.Abp;
using Volo.Abp.Data;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Domain.Services;

namespace Sinyalio.Managers.Organizations;

/// <summary>Membership rules of the current organization tenant. Call inside the tenant's scope.</summary>
public class OrganizationMembershipManager : DomainService
{
    private readonly IRepository<OrganizationMembership, Guid> _membershipRepository;
    private readonly IDataFilter _dataFilter;

    public OrganizationMembershipManager(IRepository<OrganizationMembership, Guid> membershipRepository, IDataFilter dataFilter)
    {
        _membershipRepository = membershipRepository;
        _dataFilter = dataFilter;
    }

    /// <summary>
    /// Ends every membership of a person who deletes their account. Refuses, changing nothing, while they are the
    /// last owner of an organization: it would be left with nobody to manage it.
    /// </summary>
    public async Task LeaveAllAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        using (_dataFilter.Disable<IMultiTenant>())
        {
            var memberships = await _membershipRepository.GetListAsync(m => m.UserId == userId && m.IsActive, cancellationToken: cancellationToken);
            foreach (var owned in memberships.Where(m => m.Role == OrganizationRole.Owner))
            {
                var others = await _membershipRepository.CountAsync(m => m.TenantId == owned.TenantId && m.IsActive &&
                    m.Role == OrganizationRole.Owner && m.Id != owned.Id, cancellationToken);
                if (others == 0)
                {
                    throw new BusinessException(ExceptionCodes.Account.LastOrganizationOwner);
                }
            }

            foreach (var membership in memberships)
            {
                membership.Deactivate();
            }

            await _membershipRepository.UpdateManyAsync(memberships, autoSave: true, cancellationToken);
        }
    }

    /// <summary>Adds the user, or brings back a member who was removed.</summary>
    public async Task<OrganizationMembership> AddAsync(OrganizationMembership? actor, Guid userId, OrganizationRole role,
        CancellationToken cancellationToken = default)
    {
        var tenantId = CurrentTenant.Id ?? throw new BusinessException(ExceptionCodes.Organization.TenantRequired);
        EnsureMayGrant(actor, role);
        var membership = await _membershipRepository.FirstOrDefaultAsync(m => m.UserId == userId, cancellationToken);
        if (membership is { IsActive: true })
        {
            throw new BusinessException(ExceptionCodes.Organization.AlreadyMember);
        }

        if (membership is null)
        {
            membership = new OrganizationMembership(GuidGenerator.Create(), tenantId, userId, role);
            await _membershipRepository.InsertAsync(membership, autoSave: true, cancellationToken);
        }
        else
        {
            membership.Reactivate(role);
            await _membershipRepository.UpdateAsync(membership, autoSave: true, cancellationToken);
        }

        return membership;
    }

    public async Task ChangeRoleAsync(OrganizationMembership actor, OrganizationMembership membership, OrganizationRole role,
        CancellationToken cancellationToken = default)
    {
        EnsureMayGrant(actor, role);
        EnsureMayGrant(actor, membership.Role);
        if (membership.Role == OrganizationRole.Owner && role != OrganizationRole.Owner)
        {
            await EnsureAnotherOwnerAsync(membership, cancellationToken);
        }

        membership.ChangeRole(role);
        await _membershipRepository.UpdateAsync(membership, autoSave: true, cancellationToken);
    }

    public async Task RemoveAsync(OrganizationMembership actor, OrganizationMembership membership, CancellationToken cancellationToken = default)
    {
        EnsureMayGrant(actor, membership.Role);
        if (membership.Role == OrganizationRole.Owner)
        {
            await EnsureAnotherOwnerAsync(membership, cancellationToken);
        }

        membership.Deactivate();
        await _membershipRepository.UpdateAsync(membership, autoSave: true, cancellationToken);
    }

    /// <summary>Only an owner makes or unmakes owners; a null actor is the platform provisioning the first owner.</summary>
    private static void EnsureMayGrant(OrganizationMembership? actor, OrganizationRole role)
    {
        if (role == OrganizationRole.Owner && actor is not null && actor.Role != OrganizationRole.Owner)
        {
            throw new BusinessException(ExceptionCodes.Organization.OwnerRoleReserved);
        }
    }

    private async Task EnsureAnotherOwnerAsync(OrganizationMembership owner, CancellationToken cancellationToken)
    {
        var owners = await _membershipRepository.CountAsync(
            m => m.IsActive && m.Role == OrganizationRole.Owner && m.Id != owner.Id, cancellationToken);
        if (owners == 0)
        {
            throw new BusinessException(ExceptionCodes.Organization.LastOwner);
        }
    }
}
