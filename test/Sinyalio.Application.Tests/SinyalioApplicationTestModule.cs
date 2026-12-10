using System;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Sinyalio.EntityFrameworkCore;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.BackgroundWorkers;
using Volo.Abp.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore.Sqlite;
using Volo.Abp.Modularity;
using Volo.Abp.PermissionManagement;
using Volo.Abp.Timing;
using Volo.Abp.Uow;

namespace Sinyalio;

/// <summary>
/// The real application and EF Core layers for tests that need no database (permission definitions and endpoint
/// scans). The model carries PostGIS geometry columns SQLite cannot create, so no tables are created here; tests that
/// read or write data run in Sinyalio.EntityFrameworkCore.Tests against a real PostGIS database.
/// </summary>
[DependsOn(
    typeof(SinyalioApplicationModule),
    typeof(SinyalioEntityFrameworkCoreModule),
    typeof(SinyalioTestBaseModule),
    typeof(AbpEntityFrameworkCoreSqliteModule)
)]
public class SinyalioApplicationTestModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        Configure<AbpClockOptions>(options => options.Kind = DateTimeKind.Utc);
        Configure<AbpBackgroundWorkerOptions>(options => options.IsEnabled = false);

        // Permission and tenant tables live in the host database, which these tests do not create.
        Configure<PermissionManagementOptions>(options =>
        {
            options.SaveStaticPermissionsToDatabase = false;
            options.IsDynamicPermissionStoreEnabled = false;
        });

        context.Services.Replace(ServiceDescriptor.Singleton<IDynamicPermissionDefinitionStore, NullDynamicPermissionDefinitionStore>());
        context.Services.AddAlwaysDisableUnitOfWorkTransaction();

        var connection = CreateDatabaseAndGetConnection();
        Configure<AbpDbContextOptions>(options =>
        {
            options.Configure(configurationContext => configurationContext.DbContextOptions.UseSqlite(connection));
        });
    }

    private static SqliteConnection CreateDatabaseAndGetConnection()
    {
        var connection = new AbpUnitTestSqliteConnection("Data Source=:memory:");
        connection.Open();
        return connection;
    }
}
