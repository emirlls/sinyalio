using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Sinyalio.Constants;
using Sinyalio.Notifications;
using Volo.Abp.BackgroundWorkers;
using Volo.Abp.DistributedLocking;
using Volo.Abp.Threading;

namespace Sinyalio.Workers;

/// <summary>Sends the waiting notification mails every half minute; one instance at a time.</summary>
public class NotificationEmailWorker : AsyncPeriodicBackgroundWorkerBase
{
    public NotificationEmailWorker(AbpAsyncTimer timer, IServiceScopeFactory serviceScopeFactory)
        : base(timer, serviceScopeFactory)
    {
        Timer.Period = NotificationConstants.EmailPeriodMilliseconds;
    }

    protected override async Task DoWorkAsync(PeriodicBackgroundWorkerContext workerContext)
    {
        var services = workerContext.ServiceProvider;
        await using var handle = await services.GetRequiredService<IAbpDistributedLock>().TryAcquireAsync(NotificationConstants.EmailLockName);
        if (handle is null)
        {
            return;
        }

        await services.GetRequiredService<NotificationEmailSender>().SendPendingAsync(workerContext.CancellationToken);
    }
}
