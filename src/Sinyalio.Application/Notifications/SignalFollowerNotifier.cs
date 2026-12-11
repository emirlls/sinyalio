using System.Threading.Tasks;
using Sinyalio.Enums;
using Sinyalio.Events.Signals;
using Sinyalio.Repositories.Signals;
using Volo.Abp.DependencyInjection;
using Volo.Abp.EventBus;

namespace Sinyalio.Notifications;

/// <summary>Tells a signal's followers that its status changed: the "important update" of spec §6.6.</summary>
public class SignalFollowerNotifier : ILocalEventHandler<SignalStatusChangedEvent>, ITransientDependency
{
    private readonly ISignalRepository _signalRepository;
    private readonly NotificationRecorder _recorder;

    public SignalFollowerNotifier(ISignalRepository signalRepository, NotificationRecorder recorder)
    {
        _signalRepository = signalRepository;
        _recorder = recorder;
    }

    public async Task HandleEventAsync(SignalStatusChangedEvent eventData)
    {
        foreach (var followerId in await _signalRepository.GetFollowerIdsAsync(eventData.SignalId))
        {
            await _recorder.RecordAsync(followerId, NotificationType.SignalStatusChanged, eventData.SignalId, eventData.Title,
                eventData.SignalId, eventData.Status);
        }
    }
}
