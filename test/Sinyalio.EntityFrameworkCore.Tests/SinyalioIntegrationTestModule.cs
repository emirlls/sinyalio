using System;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Sinyalio.Emailing;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.BackgroundWorkers;
using Volo.Abp.Data;
using Volo.Abp.Emailing;
using Volo.Abp.Modularity;
using Volo.Abp.PermissionManagement;
using Volo.Abp.UI.Navigation.Urls;

namespace Sinyalio;

/// <summary>
/// The host without its web server (<see cref="SinyalioHostCoreModule"/>) on the PostGIS container of
/// <see cref="PostgisFixture"/>. Mails are captured instead of sent.
/// </summary>
[DependsOn(
    typeof(SinyalioHostCoreModule),
    typeof(SinyalioTestBaseModule)
)]
public class SinyalioIntegrationTestModule : AbpModule
{
    public const string ClientUrl = "https://sinyalio.test";

    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        Configure<AbpDbConnectionOptions>(options => options.ConnectionStrings.Default = PostgisFixture.ConnectionString);
        Configure<AbpBackgroundWorkerOptions>(options => options.IsEnabled = false);
        Configure<AppUrlOptions>(options => options.Applications[SinyalioHostCoreModule.ApplicationName].RootUrl = ClientUrl);

        // Permission definitions are static in code; the tests do not need their database copies.
        Configure<PermissionManagementOptions>(options =>
        {
            options.SaveStaticPermissionsToDatabase = false;
            options.IsDynamicPermissionStoreEnabled = false;
        });
        context.Services.Replace(ServiceDescriptor.Singleton<IDynamicPermissionDefinitionStore, NullDynamicPermissionDefinitionStore>());

        context.Services.Replace(ServiceDescriptor.Singleton<IEmailSender, CapturingEmailSender>());
    }
}
