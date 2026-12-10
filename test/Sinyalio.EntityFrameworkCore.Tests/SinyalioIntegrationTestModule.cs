using System;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Sinyalio.Constants;
using Sinyalio.Data;
using Sinyalio.EntityFrameworkCore;
using Volo.Abp.AuditLogging.EntityFrameworkCore;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore.PostgreSql;
using Volo.Abp.Identity.EntityFrameworkCore;
using Volo.Abp.Modularity;
using Volo.Abp.OpenIddict.EntityFrameworkCore;
using Volo.Abp.PermissionManagement;
using Volo.Abp.PermissionManagement.EntityFrameworkCore;
using Volo.Abp.PermissionManagement.Identity;
using Volo.Abp.SettingManagement.EntityFrameworkCore;
using Volo.Abp.TenantManagement.EntityFrameworkCore;
using Volo.Abp.Timing;

namespace Sinyalio;

/// <summary>
/// The domain, identity and persistence modules of the host on the PostGIS container of <see cref="PostgisFixture"/>;
/// the web, authentication and mailing parts of the host are not started.
/// </summary>
[DependsOn(
    typeof(SinyalioApplicationModule),
    typeof(SinyalioEntityFrameworkCoreModule),
    typeof(SinyalioTestBaseModule),
    typeof(AbpEntityFrameworkCorePostgreSqlModule),
    typeof(AbpIdentityEntityFrameworkCoreModule),
    typeof(AbpOpenIddictEntityFrameworkCoreModule),
    typeof(AbpPermissionManagementDomainIdentityModule),
    typeof(AbpPermissionManagementEntityFrameworkCoreModule),
    typeof(AbpSettingManagementEntityFrameworkCoreModule),
    typeof(AbpTenantManagementEntityFrameworkCoreModule),
    typeof(AbpAuditLoggingEntityFrameworkCoreModule)
)]
public class SinyalioIntegrationTestModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        Configure<AbpClockOptions>(options => options.Kind = DateTimeKind.Utc);
        Configure<AbpDbConnectionOptions>(options => options.ConnectionStrings.Default = PostgisFixture.ConnectionString);

        context.Services.AddAbpDbContext<SinyalioHttpApiHostDbContext>(options =>
        {
            options.AddDefaultRepositories(includeAllEntities: true);
        });

        Configure<AbpDbContextOptions>(options => options.UseNpgsql(npgsql =>
        {
            npgsql.MigrationsHistoryTable(DatabaseConstants.MigrationHistoryTable);
            npgsql.UseNetTopologySuite();
        }));

        // Permission definitions are static in code; the tests do not need their database copies.
        Configure<PermissionManagementOptions>(options =>
        {
            options.SaveStaticPermissionsToDatabase = false;
            options.IsDynamicPermissionStoreEnabled = false;
        });
        context.Services.Replace(ServiceDescriptor.Singleton<IDynamicPermissionDefinitionStore, NullDynamicPermissionDefinitionStore>());

        // The host DbContext and the host-side seed contributors live in the host assembly, which is not an ABP module
        // here. ABP only property-injects types of module assemblies, so the context gets its service provider by hand.
        context.Services.AddTransient(provider =>
        {
            var dbContext = ActivatorUtilities.CreateInstance<SinyalioHttpApiHostDbContext>(provider);
            dbContext.LazyServiceProvider = provider.GetRequiredService<IAbpLazyServiceProvider>();
            return dbContext;
        });
        context.Services.AddTransient<PlatformRoleDataSeedContributor>();
    }
}
