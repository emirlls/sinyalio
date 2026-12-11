using System.Threading.Tasks;
using Sinyalio.Events.Moderation;
using Volo.Abp.DependencyInjection;
using Volo.Abp.EventBus;

namespace Sinyalio.Notifications;

/// <summary>Tells a report's owner what the moderator decided, and which signal the report counts towards.</summary>
public class ModerationNotifier : ILocalEventHandler<ReportModeratedEvent>, ITransientDependency
{
    private readonly NotificationRecorder _recorder;

    public ModerationNotifier(NotificationRecorder recorder)
    {
        _recorder = recorder;
    }

    public Task HandleEventAsync(ReportModeratedEvent eventData) =>
        _recorder.RecordAsync(eventData.OwnerId, eventData.Type, eventData.ReportId, eventData.Title, eventData.SignalId, null);
}
