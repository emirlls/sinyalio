using Sinyalio.Repositories.Signals;
using System.Linq;
using System;
using System.Threading;
using System.Threading.Tasks;
using Sinyalio.Constants;
using Sinyalio.Entities.Signals;
using Sinyalio.Enums;
using Volo.Abp;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Domain.Services;

namespace Sinyalio.Managers.Signals;

/// <summary>
/// People taking part in a published signal (spec §5.3): one answer each, which they may change or take back, and
/// following it. Every answer change is written to the signal's history and recounts it. Someone whose own report is
/// in the signal already counts as affected, so they may only say the problem is resolved: vouching for their own
/// report would let one person look like two.
/// </summary>
public class SignalParticipationManager : DomainService
{
    /// <summary>How far a device clock may run ahead before an observation counts as in the future.</summary>
    private static readonly TimeSpan ClockSkew = TimeSpan.FromMinutes(5);

    private readonly IRepository<SignalConfirmation, Guid> _confirmationRepository;
    private readonly IRepository<SignalFollow, Guid> _followRepository;
    private readonly IRepository<SignalEvent, Guid> _signalEventRepository;
    private readonly SignalCalculator _calculator;
    private readonly ISignalRepository _signalRepository;

    public SignalParticipationManager(
        IRepository<SignalConfirmation, Guid> confirmationRepository,
        IRepository<SignalFollow, Guid> followRepository,
        IRepository<SignalEvent, Guid> signalEventRepository,
        SignalCalculator calculator,
        ISignalRepository signalRepository)
    {
        _signalRepository = signalRepository;
        _confirmationRepository = confirmationRepository;
        _followRepository = followRepository;
        _signalEventRepository = signalEventRepository;
        _calculator = calculator;
    }

    /// <param name="observedAt">When the person saw it; null is now.</param>
    public async Task<SignalConfirmation> ConfirmAsync(Signal signal, Guid userId, ConfirmationType type, string? comment,
        DateTime? observedAt, CancellationToken cancellationToken = default)
    {
        EnsurePublished(signal);
        var now = Clock.Now;
        var seen = observedAt ?? now;
        if (seen > now + ClockSkew)
        {
            throw new BusinessException(ExceptionCodes.Signal.ObservedInFuture);
        }

        if (type != ConfirmationType.Resolved && await IsReporterAsync(signal.Id, userId, cancellationToken))
        {
            throw new BusinessException(ExceptionCodes.Signal.OwnReportOnlyResolved);
        }

        var confirmation = await FindConfirmationAsync(signal.Id, userId, cancellationToken);
        if (confirmation is null)
        {
            confirmation = await _confirmationRepository.InsertAsync(
                new SignalConfirmation(GuidGenerator.Create(), signal.Id, userId, type, comment, seen), autoSave: true, cancellationToken);
        }
        else
        {
            confirmation.Change(type, comment, seen, now);
            await _confirmationRepository.UpdateAsync(confirmation, autoSave: true, cancellationToken);
        }

        await RecordAsync(signal.Id, SignalEventType.ConfirmationSet, userId, cancellationToken);
        await _calculator.RecalculateAsync(signal, cancellationToken);
        return confirmation;
    }

    public async Task RemoveConfirmationAsync(Signal signal, Guid userId, CancellationToken cancellationToken = default)
    {
        EnsurePublished(signal);
        var confirmation = await FindConfirmationAsync(signal.Id, userId, cancellationToken);
        if (confirmation is null)
        {
            return;
        }

        await _confirmationRepository.DeleteAsync(confirmation, autoSave: true, cancellationToken);
        await RecordAsync(signal.Id, SignalEventType.ConfirmationRemoved, userId, cancellationToken);
        await _calculator.RecalculateAsync(signal, cancellationToken);
    }

    /// <summary>Starts following; following again changes nothing.</summary>
    public async Task FollowAsync(Signal signal, Guid userId, CancellationToken cancellationToken = default)
    {
        EnsurePublished(signal);
        if (await _followRepository.FirstOrDefaultAsync(f => f.SignalId == signal.Id && f.UserId == userId, cancellationToken) is null)
        {
            await _followRepository.InsertAsync(new SignalFollow(GuidGenerator.Create(), signal.Id, userId), autoSave: true, cancellationToken);
        }
    }

    /// <summary>Stops following; allowed on an unpublished signal too, so nobody is stuck with one.</summary>
    public async Task UnfollowAsync(Signal signal, Guid userId, CancellationToken cancellationToken = default)
    {
        var follow = await _followRepository.FirstOrDefaultAsync(f => f.SignalId == signal.Id && f.UserId == userId, cancellationToken);
        if (follow is not null)
        {
            await _followRepository.DeleteAsync(follow, autoSave: true, cancellationToken);
        }
    }

    /// <summary>Takes a person out of every signal they confirmed or followed, as when they delete their account.</summary>
    public async Task ForgetAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var confirmations = await _confirmationRepository.GetListAsync(c => c.UserId == userId, cancellationToken: cancellationToken);
        await _confirmationRepository.DeleteManyAsync(confirmations, autoSave: true, cancellationToken);
        await _followRepository.DeleteAsync(f => f.UserId == userId, autoSave: true, cancellationToken);
        foreach (var signalId in confirmations.Select(c => c.SignalId).Distinct())
        {
            await RecordAsync(signalId, SignalEventType.ConfirmationRemoved, userId, cancellationToken);
            await _calculator.RecalculateAsync(await _signalRepository.GetAsync(signalId, cancellationToken: cancellationToken), cancellationToken);
        }
    }

    /// <summary>Whether one of the person's reports is currently part of the signal.</summary>
    public async Task<bool> IsReporterAsync(Guid signalId, Guid userId, CancellationToken cancellationToken = default) =>
        (await _signalRepository.GetLinkedReportFactsAsync(signalId, cancellationToken)).Any(r => r.OwnerId == userId);

    private Task<SignalConfirmation?> FindConfirmationAsync(Guid signalId, Guid userId, CancellationToken cancellationToken) =>
        _confirmationRepository.FirstOrDefaultAsync(c => c.SignalId == signalId && c.UserId == userId, cancellationToken);

    private Task RecordAsync(Guid signalId, SignalEventType type, Guid userId, CancellationToken cancellationToken) =>
        _signalEventRepository.InsertAsync(new SignalEvent(GuidGenerator.Create(), signalId, type, null, userId, Clock.Now),
            cancellationToken: cancellationToken);

    private static void EnsurePublished(Signal signal)
    {
        if (!signal.IsPublished)
        {
            throw new BusinessException(ExceptionCodes.Signal.NotPublished);
        }
    }
}
