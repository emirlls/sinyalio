using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Options;
using Sinyalio.Entities.Moderation;
using Sinyalio.Enums;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Domain.Services;

namespace Sinyalio.Managers.Moderation;

/// <summary>Counts a person's removed reports and puts them on probation after <see cref="ModerationOptions.ProbationThreshold"/>.</summary>
public class ModerationStandingManager : DomainService
{
    private readonly IRepository<ModerationStanding, Guid> _standingRepository;
    private readonly ModerationOptions _options;

    public ModerationStandingManager(IRepository<ModerationStanding, Guid> standingRepository, IOptions<ModerationOptions> options)
    {
        _standingRepository = standingRepository;
        _options = options.Value;
    }

    /// <summary>A duplicate is not the person's fault, so it does not count.</summary>
    public async Task RecordRemovalAsync(Guid userId, ModerationReason reason, CancellationToken cancellationToken = default)
    {
        if (reason == ModerationReason.Duplicate)
        {
            return;
        }

        var standing = await _standingRepository.FindAsync(userId, cancellationToken: cancellationToken);
        if (standing is null)
        {
            standing = new ModerationStanding(userId);
            standing.RecordRemoval(_options.ProbationThreshold);
            await _standingRepository.InsertAsync(standing, autoSave: true, cancellationToken);
            return;
        }

        standing.RecordRemoval(_options.ProbationThreshold);
        await _standingRepository.UpdateAsync(standing, cancellationToken: cancellationToken);
    }

    public async Task LiftProbationAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var standing = await _standingRepository.FindAsync(userId, cancellationToken: cancellationToken);
        if (standing is null)
        {
            return;
        }

        standing.LiftProbation();
        await _standingRepository.UpdateAsync(standing, cancellationToken: cancellationToken);
    }
}
