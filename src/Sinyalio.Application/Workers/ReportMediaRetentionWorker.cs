using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Sinyalio.Constants;
using Sinyalio.Managers.Reports;
using Volo.Abp.BackgroundWorkers;
using Volo.Abp.DistributedLocking;
using Volo.Abp.Threading;
using Volo.Abp.Uow;

namespace Sinyalio.Workers;

/// <summary>Removes, a batch at a time, the photos of reports rejected longer ago than their retention.</summary>
public class ReportMediaRetentionWorker : AsyncPeriodicBackgroundWorkerBase
{
    public ReportMediaRetentionWorker(AbpAsyncTimer timer, IServiceScopeFactory serviceScopeFactory)
        : base(timer, serviceScopeFactory)
    {
        Timer.Period = ReportConstants.MediaCleanupPeriodMilliseconds;
    }

    protected override async Task DoWorkAsync(PeriodicBackgroundWorkerContext workerContext)
    {
        var services = workerContext.ServiceProvider;
        await using var handle = await services.GetRequiredService<IAbpDistributedLock>().TryAcquireAsync(ReportConstants.MediaCleanupLockName);
        if (handle is null)
        {
            return;
        }

        using var unitOfWork = services.GetRequiredService<IUnitOfWorkManager>().Begin(requiresNew: true);
        await services.GetRequiredService<ReportMediaCleaner>().RemoveExpiredAsync(workerContext.CancellationToken);
        await unitOfWork.CompleteAsync(workerContext.CancellationToken);
    }
}
