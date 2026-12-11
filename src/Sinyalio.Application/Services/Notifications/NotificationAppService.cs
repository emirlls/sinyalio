using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Sinyalio.Constants;
using Sinyalio.Dtos.Notifications;
using Sinyalio.Entities.Notifications;
using Sinyalio.Repositories.Notifications;
using Volo.Abp;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Users;

namespace Sinyalio.Services.Notifications;

[Authorize]
public class NotificationAppService : SinyalioAppService, INotificationAppService
{
    private readonly INotificationRepository _notificationRepository;
    private readonly IRepository<NotificationPreference, Guid> _preferenceRepository;

    public NotificationAppService(INotificationRepository notificationRepository,
        IRepository<NotificationPreference, Guid> preferenceRepository)
    {
        _notificationRepository = notificationRepository;
        _preferenceRepository = preferenceRepository;
    }

    public async Task<ListResultDto<NotificationDto>> GetListAsync(CancellationToken cancellationToken = default)
    {
        var notifications = await _notificationRepository.GetOwnedListAsync(CurrentUser.GetId(), NotificationConstants.MaxListCount,
            cancellationToken);
        return new ListResultDto<NotificationDto>(notifications.Select(ToDto).ToList());
    }

    public Task<int> GetUnreadCountAsync(CancellationToken cancellationToken = default) =>
        _notificationRepository.GetUnreadCountAsync(CurrentUser.GetId(), cancellationToken);

    public async Task MarkReadAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var notification = await _notificationRepository.FindOwnedAsync(id, CurrentUser.GetId(), cancellationToken)
                           ?? throw new BusinessException(ExceptionCodes.Notification.NotFound);
        notification.MarkRead(Clock.Now);
        await _notificationRepository.UpdateAsync(notification, autoSave: true, cancellationToken);
    }

    public async Task MarkAllReadAsync(CancellationToken cancellationToken = default)
    {
        var unread = await _notificationRepository.GetUnreadOwnedListAsync(CurrentUser.GetId(), cancellationToken);
        foreach (var notification in unread)
        {
            notification.MarkRead(Clock.Now);
        }

        await _notificationRepository.UpdateManyAsync(unread, autoSave: true, cancellationToken);
    }

    public async Task<NotificationPreferenceDto> GetPreferenceAsync(CancellationToken cancellationToken = default)
    {
        var preference = await _preferenceRepository.FindAsync(CurrentUser.GetId(), cancellationToken: cancellationToken);
        return new NotificationPreferenceDto { EmailEnabled = preference?.EmailEnabled ?? true };
    }

    public async Task<NotificationPreferenceDto> UpdatePreferenceAsync(NotificationPreferenceDto input,
        CancellationToken cancellationToken = default)
    {
        var userId = CurrentUser.GetId();
        var preference = await _preferenceRepository.FindAsync(userId, cancellationToken: cancellationToken);
        if (preference is null)
        {
            await _preferenceRepository.InsertAsync(new NotificationPreference(userId, input.EmailEnabled), autoSave: true, cancellationToken);
        }
        else
        {
            preference.SetEmail(input.EmailEnabled);
            await _preferenceRepository.UpdateAsync(preference, autoSave: true, cancellationToken);
        }

        return new NotificationPreferenceDto { EmailEnabled = input.EmailEnabled };
    }

    private static NotificationDto ToDto(Notification notification) => new(
        notification.Id,
        notification.Type,
        notification.SubjectId,
        notification.Subject,
        notification.SignalId,
        notification.SignalStatus,
        notification.IsRead,
        notification.CreationTime);
}
