using System;
using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace Sinyalio.Entities.Organizations;

/// <summary>An area the organization may analyse, with everything inside it (product spec §4.3: only authorised areas).</summary>
public class OrganizationAreaScope : CreationAuditedEntity<Guid>, IMultiTenant
{
    public Guid? TenantId { get; private set; }

    public Guid AreaId { get; private set; }

    protected OrganizationAreaScope()
    {
    }

    public OrganizationAreaScope(Guid id, Guid tenantId, Guid areaId) : base(id)
    {
        TenantId = Check.NotDefaultOrNull<Guid>(tenantId, nameof(tenantId));
        AreaId = Check.NotDefaultOrNull<Guid>(areaId, nameof(areaId));
    }
}
