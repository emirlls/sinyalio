using System;
using System.Threading;
using System.Threading.Tasks;
using Sinyalio.Dtos.Signals;
using Volo.Abp.Application.Services;

namespace Sinyalio.Services.Signals;

/// <summary>The current user's part in a published signal (spec §5.3): their answer and whether they follow it.</summary>
public interface ISignalParticipationAppService : IApplicationService
{
    Task<MySignalParticipationDto> GetMineAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Gives or replaces the user's answer.</summary>
    Task<MySignalParticipationDto> ConfirmAsync(Guid id, ConfirmSignalDto input, CancellationToken cancellationToken = default);

    Task RemoveConfirmationAsync(Guid id, CancellationToken cancellationToken = default);

    Task FollowAsync(Guid id, CancellationToken cancellationToken = default);

    Task UnfollowAsync(Guid id, CancellationToken cancellationToken = default);
}
