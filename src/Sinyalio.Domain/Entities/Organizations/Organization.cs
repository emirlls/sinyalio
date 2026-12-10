using System;
using Sinyalio.Constants;
using Sinyalio.Enums;
using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace Sinyalio.Entities.Organizations;

/// <summary>An institution using the analysis panel; one per tenant, its id is the tenant id (REFERENCE_MAPPING C7).</summary>
public class Organization : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    public Guid? TenantId { get; private set; }

    public string Name { get; private set; } = default!;

    public OrganizationKind Kind { get; private set; }

    protected Organization()
    {
    }

    public Organization(Guid tenantId, string name, OrganizationKind kind) : base(tenantId)
    {
        TenantId = Check.NotDefaultOrNull<Guid>(tenantId, nameof(tenantId));
        Name = Check.NotNullOrWhiteSpace(name, nameof(name), OrganizationConstants.MaxNameLength, OrganizationConstants.MinNameLength).Trim();
        Kind = kind;
    }
}
