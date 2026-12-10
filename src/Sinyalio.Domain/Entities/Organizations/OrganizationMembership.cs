using System;
using Sinyalio.Enums;
using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace Sinyalio.Entities.Organizations;

/// <summary>A global user's membership in one organization tenant.</summary>
public class OrganizationMembership : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    public Guid? TenantId { get; private set; }

    public Guid UserId { get; private set; }

    public OrganizationRole Role { get; private set; }

    public bool IsActive { get; private set; }

    protected OrganizationMembership()
    {
    }

    public OrganizationMembership(Guid id, Guid tenantId, Guid userId, OrganizationRole role) : base(id)
    {
        TenantId = Check.NotDefaultOrNull<Guid>(tenantId, nameof(tenantId));
        UserId = Check.NotDefaultOrNull<Guid>(userId, nameof(userId));
        Role = role;
        IsActive = true;
    }

    public void ChangeRole(OrganizationRole role) => Role = role;

    public void Deactivate() => IsActive = false;

    public void Reactivate(OrganizationRole role)
    {
        Role = role;
        IsActive = true;
    }
}
