using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Sinyalio.Workers;
using Volo.Abp;
using Volo.Abp.Application;
using Volo.Abp.BackgroundWorkers;
using Volo.Abp.DistributedLocking;
using Volo.Abp.Identity;
using Volo.Abp.Mapperly;
using Volo.Abp.Modularity;
using Volo.Abp.PermissionManagement;

namespace Sinyalio;

[DependsOn(
    typeof(SinyalioDomainModule),
    typeof(SinyalioApplicationContractsModule),
    typeof(AbpDddApplicationModule),
    typeof(AbpMapperlyModule),
    typeof(AbpBackgroundWorkersModule),
    typeof(AbpDistributedLockingAbstractionsModule),
    typeof(AbpIdentityDomainModule),
    typeof(AbpPermissionManagementDomainModule)
)]
public class SinyalioApplicationModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddMapperlyObjectMapper<SinyalioApplicationModule>();
    }

    /// <summary>Registered always; <c>AbpBackgroundWorkerOptions.IsEnabled</c> keeps them from running in tests.</summary>
    public override async Task OnApplicationInitializationAsync(ApplicationInitializationContext context)
    {
        await context.AddBackgroundWorkerAsync<NotificationEmailWorker>();
        await context.AddBackgroundWorkerAsync<NotificationRetentionWorker>();
        await context.AddBackgroundWorkerAsync<ReportMediaRetentionWorker>();
    }
}
