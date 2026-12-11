using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Sinyalio.Dtos.Signals;
using Sinyalio.Entities.Signals;
using Sinyalio.Managers.Signals;
using Sinyalio.Permissions.Signals;
using Sinyalio.Repositories.Signals;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Users;

namespace Sinyalio.Services.Signals;

[Authorize(SignalPermissions.Default)]
public class SignalParticipationAppService : SinyalioAppService, ISignalParticipationAppService
{
    private readonly ISignalRepository _signalRepository;
    private readonly IRepository<SignalConfirmation, Guid> _confirmationRepository;
    private readonly IRepository<SignalFollow, Guid> _followRepository;
    private readonly SignalParticipationManager _participationManager;

    public SignalParticipationAppService(
        ISignalRepository signalRepository,
        IRepository<SignalConfirmation, Guid> confirmationRepository,
        IRepository<SignalFollow, Guid> followRepository,
        SignalParticipationManager participationManager)
    {
        _signalRepository = signalRepository;
        _confirmationRepository = confirmationRepository;
        _followRepository = followRepository;
        _participationManager = participationManager;
    }

    public virtual async Task<MySignalParticipationDto> GetMineAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await GetSignalAsync(id, cancellationToken);
        return await MineAsync(id, cancellationToken);
    }

    [Authorize(SignalPermissions.Participate)]
    public virtual async Task<MySignalParticipationDto> ConfirmAsync(Guid id, ConfirmSignalDto input, CancellationToken cancellationToken = default)
    {
        var signal = await GetSignalAsync(id, cancellationToken);
        await _participationManager.ConfirmAsync(signal, CurrentUser.GetId(), input.Type, input.Comment, input.ObservedAt, cancellationToken);
        return await MineAsync(id, cancellationToken);
    }

    [Authorize(SignalPermissions.Participate)]
    public virtual async Task RemoveConfirmationAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await _participationManager.RemoveConfirmationAsync(await GetSignalAsync(id, cancellationToken), CurrentUser.GetId(), cancellationToken);
    }

    public virtual async Task FollowAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await _participationManager.FollowAsync(await GetSignalAsync(id, cancellationToken), CurrentUser.GetId(), cancellationToken);
    }

    public virtual async Task UnfollowAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await _participationManager.UnfollowAsync(await GetSignalAsync(id, cancellationToken), CurrentUser.GetId(), cancellationToken);
    }

    private async Task<MySignalParticipationDto> MineAsync(Guid signalId, CancellationToken cancellationToken)
    {
        var userId = CurrentUser.GetId();
        var confirmation = await _confirmationRepository.FirstOrDefaultAsync(c => c.SignalId == signalId && c.UserId == userId, cancellationToken);
        return new MySignalParticipationDto
        {
            Confirmation = confirmation?.Type,
            ConfirmedObservedAt = confirmation?.ObservedAt,
            Following = await _followRepository.AnyAsync(f => f.SignalId == signalId && f.UserId == userId, cancellationToken),
            IsReporter = await _participationManager.IsReporterAsync(signalId, userId, cancellationToken)
        };
    }

    /// <summary>Unknown signals are not found; whether one is published is the manager's rule.</summary>
    private async Task<Signal> GetSignalAsync(Guid id, CancellationToken cancellationToken) =>
        await _signalRepository.FindAsync(id, cancellationToken: cancellationToken)
        ?? throw new EntityNotFoundException(typeof(Signal), id);
}
