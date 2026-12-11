using Sinyalio.Platform;
using System;
using System.IO;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Sinyalio.Account;
using Sinyalio.Constants;
using Sinyalio.Data.Areas;
using Sinyalio.Emailing;
using Sinyalio.Managers.Moderation;
using Sinyalio.Managers.Reports;
using Sinyalio.Managers.Signals;
using Sinyalio.EntityFrameworkCore;
using Volo.Abp.Account;
using Volo.Abp.BlobStoring;
using Volo.Abp.BlobStoring.FileSystem;
using Volo.Abp.AuditLogging.EntityFrameworkCore;
using Volo.Abp.Emailing;
using Volo.Abp.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore.PostgreSql;
using Volo.Abp.Identity;
using Volo.Abp.Identity.AspNetCore;
using Volo.Abp.Identity.EntityFrameworkCore;
using Volo.Abp.Localization;
using Volo.Abp.Modularity;
using Volo.Abp.MultiTenancy;
using Volo.Abp.OpenIddict.EntityFrameworkCore;
using Volo.Abp.PermissionManagement.EntityFrameworkCore;
using Volo.Abp.PermissionManagement.Identity;
using Volo.Abp.PermissionManagement.OpenIddict;
using Volo.Abp.SettingManagement.EntityFrameworkCore;
using Volo.Abp.TenantManagement.EntityFrameworkCore;
using Volo.Abp.Timing;
using Volo.Abp.UI.Navigation.Urls;
using Volo.Abp.VirtualFileSystem;

namespace Sinyalio;

/// <summary>
/// The host's composition without a web server: the database (one DbContext for Sinyalio and the ABP modules),
/// tenancy, accounts, account mails and seeding. <see cref="SinyalioHttpApiHostModule"/> adds the HTTP side; the
/// integration tests start this module alone against a real PostGIS database.
/// </summary>
[DependsOn(
    typeof(SinyalioApplicationModule),
    typeof(AbpBlobStoringFileSystemModule),
    typeof(SinyalioEntityFrameworkCoreModule),
    typeof(AbpEntityFrameworkCorePostgreSqlModule),
    typeof(AbpAccountApplicationModule),
    // Identity on ASP.NET Core Identity: the sign-in manager and the e-mail confirmation / password-reset token providers.
    typeof(AbpIdentityAspNetCoreModule),
    typeof(AbpIdentityEntityFrameworkCoreModule),
    typeof(AbpOpenIddictEntityFrameworkCoreModule),
    typeof(AbpPermissionManagementDomainIdentityModule),
    typeof(AbpPermissionManagementDomainOpenIddictModule),
    typeof(AbpPermissionManagementEntityFrameworkCoreModule),
    typeof(AbpSettingManagementEntityFrameworkCoreModule),
    typeof(AbpAuditLoggingEntityFrameworkCoreModule),
    typeof(AbpTenantManagementEntityFrameworkCoreModule)
)]
public class SinyalioHostCoreModule : AbpModule
{
    public const string ApplicationName = "Sinyalio";

    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        var configuration = context.Services.GetConfiguration();

        Configure<AbpClockOptions>(options => options.Kind = DateTimeKind.Utc);
        Configure<AbpMultiTenancyOptions>(options => options.IsEnabled = true);
        Configure<AbpLocalizationOptions>(options =>
        {
            options.Languages.Add(new LanguageInfo("tr", "tr", "Türkçe"));
            options.Languages.Add(new LanguageInfo("en", "en", "English"));
        });

        ConfigureDatabase(context);
        ConfigureEmailing(context, configuration);
        ConfigureBlobStoring(configuration);
        Configure<AreaSeedOptions>(configuration.GetSection("AreaSeed"));
        Configure<ReportOptions>(configuration.GetSection(ReportOptions.SectionName));
        Configure<SignalOptions>(configuration.GetSection(SignalOptions.SectionName));
        Configure<ModerationOptions>(configuration.GetSection(ModerationOptions.SectionName));
        Configure<PlatformOptions>(configuration.GetSection(PlatformOptions.SectionName));
    }

    private static void ConfigureDatabase(ServiceConfigurationContext context)
    {
        context.Services.AddAbpDbContext<SinyalioHttpApiHostDbContext>(options =>
        {
            options.AddDefaultRepositories(includeAllEntities: true);
        });

        context.Services.Configure<AbpDbContextOptions>(options => options.UseNpgsql(npgsql =>
        {
            npgsql.MigrationsHistoryTable(DatabaseConstants.MigrationHistoryTable, DatabaseConstants.MigrationHistorySchema);
            npgsql.UseNetTopologySuite();
        }));
    }

    /// <summary>
    /// Password-reset and e-mail confirmation mails link to the web client (App:ClientUrl) and use the templates in
    /// Emailing/Templates. SMTP itself is configured through the Abp.Mailing.* settings (Settings__ environment
    /// variables on the server); debug builds log mails instead of sending them.
    /// </summary>
    private void ConfigureEmailing(ServiceConfigurationContext context, IConfiguration configuration)
    {
        Configure<AppUrlOptions>(options =>
        {
            var app = options.Applications[ApplicationName];
            app.RootUrl = configuration["App:ClientUrl"];
            app.Urls[AccountUrlNames.PasswordReset] = "reset-password";
            app.Urls[SinyalioAccountEmailer.EmailConfirmationUrlName] = "confirm-email";
        });

        Configure<AbpVirtualFileSystemOptions>(options => options.FileSets.AddEmbedded<SinyalioHostCoreModule>(ApplicationName));

        // A reset link is a password substitute in an inbox; it should not stay valid for ABP's default of a day.
        Configure<AbpPasswordResetTokenProviderOptions>(options => options.TokenLifespan = TimeSpan.FromHours(2));
        // A confirmation link only proves ownership of the address, so a new user gets a whole day for it.
        Configure<AbpEmailConfirmationTokenProviderOptions>(options => options.TokenLifespan = TimeSpan.FromHours(24));
        Configure<MailSendLimitOptions>(configuration.GetSection("Mail"));

#if DEBUG
        context.Services.Replace(ServiceDescriptor.Singleton<IEmailSender, NullEmailSender>());
#endif
    }

    private void ConfigureBlobStoring(IConfiguration configuration)
    {
        var basePath = configuration["BlobStoring:FileSystemPath"];
        if (string.IsNullOrWhiteSpace(basePath))
        {
            basePath = Path.Combine(AppContext.BaseDirectory, "data", "blobs");
        }

        Configure<AbpBlobStoringOptions>(options =>
        {
            options.Containers.ConfigureDefault(container =>
            {
                container.UseFileSystem(fileSystem => fileSystem.BasePath = basePath);
            });
        });
    }
}
