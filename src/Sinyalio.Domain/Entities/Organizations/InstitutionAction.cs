using System;
using Sinyalio.Constants;
using Sinyalio.Enums;
using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace Sinyalio.Entities.Organizations;

/// <summary>
/// What an organization records it is doing about a signal: the public summary is shown on the signal, the internal
/// note never leaves the organization (REFERENCE_MAPPING: InstitutionAction).
/// </summary>
public class InstitutionAction : CreationAuditedAggregateRoot<Guid>, IMultiTenant
{
    public Guid? TenantId { get; private set; }

    public Guid SignalId { get; private set; }

    /// <summary>Who recorded it; members are host users, so <c>CreatorId</c> stays empty.</summary>
    public Guid UserId { get; private set; }

    public InstitutionStatus Status { get; private set; }

    public string PublicSummary { get; private set; } = default!;

    public string? InternalNote { get; private set; }

    protected InstitutionAction()
    {
    }

    public InstitutionAction(Guid id, Guid tenantId, Guid signalId, Guid userId, InstitutionStatus status, string publicSummary,
        string? internalNote) : base(id)
    {
        TenantId = Check.NotDefaultOrNull<Guid>(tenantId, nameof(tenantId));
        SignalId = signalId;
        UserId = userId;
        Status = status;
        if (string.IsNullOrWhiteSpace(publicSummary))
        {
            throw new BusinessException(ExceptionCodes.Organization.ActionSummaryRequired);
        }

        PublicSummary = Check.Length(publicSummary.Trim(), nameof(publicSummary), OrganizationConstants.MaxPublicSummaryLength)!;
        InternalNote = string.IsNullOrWhiteSpace(internalNote)
            ? null
            : Check.Length(internalNote.Trim(), nameof(internalNote), OrganizationConstants.MaxInternalNoteLength);
    }
}
