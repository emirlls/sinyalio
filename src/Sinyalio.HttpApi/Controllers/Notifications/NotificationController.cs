using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sinyalio.Dtos.Notifications;
using Sinyalio.Services.Notifications;
using Volo.Abp;
using Volo.Abp.Application.Dtos;

namespace Sinyalio.Controllers.Notifications;

[Authorize]
[RemoteService(Name = SinyalioRemoteServiceConsts.RemoteServiceName)]
[Area(SinyalioRemoteServiceConsts.ModuleName)]
[Route(SinyalioRemoteServiceConsts.RoutePrefix + "/notifications")]
public class NotificationController : SinyalioController, INotificationAppService
{
    private readonly INotificationAppService _notificationAppService;

    public NotificationController(INotificationAppService notificationAppService)
    {
        _notificationAppService = notificationAppService;
    }

    /// <summary>The current user's notifications, newest first.</summary>
    [HttpGet]
    public Task<ListResultDto<NotificationDto>> GetListAsync(CancellationToken cancellationToken = default)
        => _notificationAppService.GetListAsync(cancellationToken);

    [HttpGet("unread-count")]
    public Task<int> GetUnreadCountAsync(CancellationToken cancellationToken = default)
        => _notificationAppService.GetUnreadCountAsync(cancellationToken);

    [HttpPost("{id:guid}/read")]
    public Task MarkReadAsync(Guid id, CancellationToken cancellationToken = default)
        => _notificationAppService.MarkReadAsync(id, cancellationToken);

    [HttpPost("read-all")]
    public Task MarkAllReadAsync(CancellationToken cancellationToken = default)
        => _notificationAppService.MarkAllReadAsync(cancellationToken);

    [HttpGet("preference")]
    public Task<NotificationPreferenceDto> GetPreferenceAsync(CancellationToken cancellationToken = default)
        => _notificationAppService.GetPreferenceAsync(cancellationToken);

    [HttpPut("preference")]
    public Task<NotificationPreferenceDto> UpdatePreferenceAsync(NotificationPreferenceDto input, CancellationToken cancellationToken = default)
        => _notificationAppService.UpdatePreferenceAsync(input, cancellationToken);
}
