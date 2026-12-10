using System;
using System.Threading;
using System.Threading.Tasks;
using Sinyalio.Dtos.Notifications;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;

namespace Sinyalio.Services.Notifications;

/// <summary>The current user's notifications and their mail preference.</summary>
public interface INotificationAppService : IApplicationService
{
    /// <summary>Newest first, at most 50.</summary>
    Task<ListResultDto<NotificationDto>> GetListAsync(CancellationToken cancellationToken = default);

    Task<int> GetUnreadCountAsync(CancellationToken cancellationToken = default);

    Task MarkReadAsync(Guid id, CancellationToken cancellationToken = default);

    Task MarkAllReadAsync(CancellationToken cancellationToken = default);

    Task<NotificationPreferenceDto> GetPreferenceAsync(CancellationToken cancellationToken = default);

    Task<NotificationPreferenceDto> UpdatePreferenceAsync(NotificationPreferenceDto input, CancellationToken cancellationToken = default);
}
