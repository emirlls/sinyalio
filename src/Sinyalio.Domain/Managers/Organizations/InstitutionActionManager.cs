using System;
using System.Threading;
using System.Threading.Tasks;
using Sinyalio.Constants;
using Sinyalio.Entities.Organizations;
using Sinyalio.Entities.Signals;
using Sinyalio.Enums;
using Sinyalio.Repositories.Signals;
using Volo.Abp;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Domain.Services;

namespace Sinyalio.Managers.Organizations;

/// <summary>Records an organization's action on a signal in its areas and moves the signal's institution status.</summary>
public class InstitutionActionManager : DomainService
{
    private readonly OrganizationScopeProvider _scopeProvider;
    private readonly ISignalRepository _signalRepository;
    private readonly IRepository<InstitutionAction, Guid> _actionRepository;
    private readonly IRepository<SignalEvent, Guid> _signalEventRepository;

    public InstitutionActionManager(
        OrganizationScopeProvider scopeProvider,
        ISignalRepository signalRepository,
        IRepository<InstitutionAction, Guid> actionRepository,
        IRepository<SignalEvent, Guid> signalEventRepository)
    {
        _scopeProvider = scopeProvider;
        _signalRepository = signalRepository;
        _actionRepository = actionRepository;
        _signalEventRepository = signalEventRepository;
    }

    public async Task EnsureInScopeAsync(Guid signalId, CancellationToken cancellationToken = default)
    {
        if (!await _scopeProvider.ContainsAsync(signalId, cancellationToken))
        {
            throw new BusinessException(ExceptionCodes.Organization.SignalOutOfScope);
        }
    }

    public async Task<InstitutionAction> RecordAsync(Guid signalId, Guid userId, InstitutionStatus status, string publicSummary,
        string? internalNote, CancellationToken cancellationToken = default)
    {
        var tenantId = CurrentTenant.Id ?? throw new BusinessException(ExceptionCodes.Organization.TenantRequired);
        await EnsureInScopeAsync(signalId, cancellationToken);
        var action = new InstitutionAction(GuidGenerator.Create(), tenantId, signalId, userId, status, publicSummary, internalNote);
        await _actionRepository.InsertAsync(action, cancellationToken: cancellationToken);

        var signal = await _signalRepository.GetAsync(signalId, cancellationToken: cancellationToken);
        signal.SetInstitutionStatus(status);
        await _signalRepository.UpdateAsync(signal, cancellationToken: cancellationToken);
        await _signalEventRepository.InsertAsync(new SignalEvent(GuidGenerator.Create(), signalId,
            SignalEventType.InstitutionStatusChanged, null, userId, Clock.Now), autoSave: true, cancellationToken);
        return action;
    }
}
