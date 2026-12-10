using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Sinyalio.Dtos.Organizations;
using Sinyalio.Entities.Organizations;
using Sinyalio.Managers.Organizations;
using Sinyalio.Permissions.Organizations;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Identity;
using Volo.Abp.Users;

namespace Sinyalio.Services.Organizations;

[Authorize(InstitutionActionPermissions.Default)]
public class InstitutionActionAppService : SinyalioAppService, IInstitutionActionAppService
{
    private readonly OrganizationAccessManager _accessManager;
    private readonly InstitutionActionManager _actionManager;
    private readonly IRepository<InstitutionAction, Guid> _actionRepository;
    private readonly IIdentityUserRepository _userRepository;

    public InstitutionActionAppService(
        OrganizationAccessManager accessManager,
        InstitutionActionManager actionManager,
        IRepository<InstitutionAction, Guid> actionRepository,
        IIdentityUserRepository userRepository)
    {
        _accessManager = accessManager;
        _actionManager = actionManager;
        _actionRepository = actionRepository;
        _userRepository = userRepository;
    }

    public virtual async Task<ListResultDto<InstitutionActionDto>> GetListAsync(Guid signalId, CancellationToken cancellationToken = default)
    {
        await _accessManager.EnsureActiveMemberAsync(CurrentUser.GetId(), cancellationToken);
        await _actionManager.EnsureInScopeAsync(signalId, cancellationToken);
        var actions = (await _actionRepository.GetListAsync(a => a.SignalId == signalId, cancellationToken: cancellationToken))
            .OrderByDescending(a => a.CreationTime).ToList();
        var names = await UserNamesAsync(actions.Select(a => a.UserId).Distinct().ToArray(), cancellationToken);
        return new ListResultDto<InstitutionActionDto>(actions.Select(a => ToDto(a, names)).ToList());
    }

    [Authorize(InstitutionActionPermissions.Manage)]
    public virtual async Task<InstitutionActionDto> RecordAsync(Guid signalId, RecordInstitutionActionDto input,
        CancellationToken cancellationToken = default)
    {
        var userId = CurrentUser.GetId();
        await _accessManager.EnsureActiveMemberAsync(userId, cancellationToken);
        var action = await _actionManager.RecordAsync(signalId, userId, input.Status, input.PublicSummary, input.InternalNote, cancellationToken);
        return ToDto(action, new Dictionary<Guid, string> { [userId] = CurrentUser.UserName ?? "" });
    }

    private async Task<Dictionary<Guid, string>> UserNamesAsync(Guid[] ids, CancellationToken cancellationToken)
    {
        using (CurrentTenant.Change(null))
        {
            return (await _userRepository.GetListByIdsAsync(ids, cancellationToken: cancellationToken)).ToDictionary(u => u.Id, u => u.UserName);
        }
    }

    private static InstitutionActionDto ToDto(InstitutionAction action, IReadOnlyDictionary<Guid, string> names) => new()
    {
        Id = action.Id,
        SignalId = action.SignalId,
        Status = action.Status,
        PublicSummary = action.PublicSummary,
        InternalNote = action.InternalNote,
        RecordedBy = names.GetValueOrDefault(action.UserId),
        CreationTime = action.CreationTime
    };
}
