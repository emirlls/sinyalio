using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sinyalio.Dtos.Signals;
using Sinyalio.Permissions.Signals;
using Sinyalio.Services.Signals;
using Volo.Abp;

namespace Sinyalio.Controllers.Signals;

[Authorize(SignalPermissions.Default)]
[RemoteService(Name = SinyalioRemoteServiceConsts.RemoteServiceName)]
[Area(SinyalioRemoteServiceConsts.ModuleName)]
[Route(SinyalioRemoteServiceConsts.RoutePrefix + "/signals/{id:guid}")]
public class SignalParticipationController : SinyalioController, ISignalParticipationAppService
{
    private readonly ISignalParticipationAppService _participationAppService;

    public SignalParticipationController(ISignalParticipationAppService participationAppService)
    {
        _participationAppService = participationAppService;
    }

    [HttpGet("me")]
    public Task<MySignalParticipationDto> GetMineAsync(Guid id, CancellationToken cancellationToken = default)
        => _participationAppService.GetMineAsync(id, cancellationToken);

    [HttpPost("confirmations")]
    [Authorize(SignalPermissions.Participate)]
    public Task<MySignalParticipationDto> ConfirmAsync(Guid id, ConfirmSignalDto input, CancellationToken cancellationToken = default)
        => _participationAppService.ConfirmAsync(id, input, cancellationToken);

    [HttpDelete("confirmations/me")]
    [Authorize(SignalPermissions.Participate)]
    public Task RemoveConfirmationAsync(Guid id, CancellationToken cancellationToken = default)
        => _participationAppService.RemoveConfirmationAsync(id, cancellationToken);

    [HttpPost("follow")]
    public Task FollowAsync(Guid id, CancellationToken cancellationToken = default)
        => _participationAppService.FollowAsync(id, cancellationToken);

    [HttpDelete("follow")]
    public Task UnfollowAsync(Guid id, CancellationToken cancellationToken = default)
        => _participationAppService.UnfollowAsync(id, cancellationToken);
}
