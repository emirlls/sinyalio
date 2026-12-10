using System;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Sinyalio.Emailing;
using Sinyalio.Notifications;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.BackgroundWorkers;
using Volo.Abp.BlobStoring;
using Volo.Abp.BlobStoring.FileSystem;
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

    /// <summary>Blobs of this test run, apart from any other run.</summary>
    public static readonly string BlobPath = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "sinyalio-tests", Guid.NewGuid().ToString("N"));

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
        context.Services.AddSingleton<MailFailures>();
        context.Services.Replace(ServiceDescriptor.Transient<INotificationMailer, ControllableNotificationMailer>());

        Configure<AbpBlobStoringOptions>(options => options.Containers.ConfigureDefault(container =>
            container.UseFileSystem(fileSystem => fileSystem.BasePath = BlobPath)));
    }
}
