using System;
using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace Sinyalio.Entities.Organizations;

/// <summary>A record that someone exported data: who, when, with which filters and how many rows (product spec §13.4).</summary>
public class OrganizationExport : CreationAuditedEntity<Guid>, IMultiTenant
{
    public const int MaxFilterLength = 1024;

    public Guid? TenantId { get; private set; }

    /// <summary>
    /// Who exported. Stored here because members are host users: ABP leaves <c>CreatorId</c> empty when a user of
    /// another tenant writes a tenant's row.
    /// </summary>
    public Guid UserId { get; private set; }

    public string Filter { get; private set; } = default!;

    public int RowCount { get; private set; }

    protected OrganizationExport()
    {
    }

    public OrganizationExport(Guid id, Guid tenantId, Guid userId, string filter, int rowCount) : base(id)
    {
        TenantId = Check.NotDefaultOrNull<Guid>(tenantId, nameof(tenantId));
        UserId = Check.NotDefaultOrNull<Guid>(userId, nameof(userId));
        Filter = Check.NotNull(filter, nameof(filter), MaxFilterLength);
        RowCount = rowCount;
    }
}
