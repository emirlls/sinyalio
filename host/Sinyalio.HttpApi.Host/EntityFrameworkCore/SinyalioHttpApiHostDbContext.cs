using Sinyalio.Entities.Organizations;
using Sinyalio.Entities.Areas;
using Sinyalio.Entities.Categories;
using Sinyalio.Entities.Moderation;
using Sinyalio.Entities.Profiles;
using Sinyalio.Entities.Notifications;
using Sinyalio.Entities.Reports;
using Sinyalio.Entities.Signals;
using Microsoft.EntityFrameworkCore;
using Volo.Abp.AuditLogging;
using Volo.Abp.AuditLogging.EntityFrameworkCore;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.EntityFrameworkCore;
using Volo.Abp.Identity;
using Volo.Abp.Identity.EntityFrameworkCore;
using Volo.Abp.OpenIddict.Applications;
using Volo.Abp.OpenIddict.Authorizations;
using Volo.Abp.OpenIddict.EntityFrameworkCore;
using Volo.Abp.OpenIddict.Scopes;
using Volo.Abp.OpenIddict.Tokens;
using Volo.Abp.PermissionManagement;
using Volo.Abp.PermissionManagement.EntityFrameworkCore;
using Volo.Abp.SettingManagement;
using Volo.Abp.SettingManagement.EntityFrameworkCore;
using Volo.Abp.TenantManagement;
using Volo.Abp.TenantManagement.EntityFrameworkCore;
using Sinyalio.Extensions;

namespace Sinyalio.EntityFrameworkCore;

/// <summary>
/// The host's single DbContext: it replaces the module contexts at runtime (one connection and one
/// transaction per unit of work) and is the context migrations are generated from.
/// Every table is snake_case and ABP module tables carry no "Abp" prefix (see <see cref="AbpModuleTableNames"/>).
/// </summary>
[ReplaceDbContext(typeof(ISinyalioDbContext))]
[ReplaceDbContext(typeof(IIdentityDbContext))]
[ReplaceDbContext(typeof(IOpenIddictDbContext))]
[ReplaceDbContext(typeof(IPermissionManagementDbContext))]
[ReplaceDbContext(typeof(ISettingManagementDbContext))]
[ReplaceDbContext(typeof(ITenantManagementDbContext))]
[ReplaceDbContext(typeof(IAuditLoggingDbContext))]
[ConnectionStringName(SinyalioDbProperties.ConnectionStringName)]
public class SinyalioHttpApiHostDbContext :
    AbpDbContext<SinyalioHttpApiHostDbContext>,
    ISinyalioDbContext,
    IIdentityDbContext,
    IOpenIddictDbContext,
    IPermissionManagementDbContext,
    ISettingManagementDbContext,
    ITenantManagementDbContext,
    IAuditLoggingDbContext
{
    // Sinyalio
    public DbSet<Category> Categories { get; set; } = default!;
    public DbSet<Area> Areas { get; set; } = default!;
    public DbSet<Report> Reports { get; set; } = default!;
    public DbSet<ReportEvent> ReportEvents { get; set; } = default!;

    public DbSet<ModerationCase> ModerationCases { get; set; } = default!;

    public DbSet<ModerationStanding> ModerationStandings { get; set; } = default!;

    public DbSet<ReportFlag> ReportFlags { get; set; } = default!;

    public DbSet<UserProfile> UserProfiles { get; set; } = default!;

    public DbSet<Signal> Signals { get; set; } = default!;

    public DbSet<SignalReport> SignalReports { get; set; } = default!;

    public DbSet<SignalEvent> SignalEvents { get; set; } = default!;
    public DbSet<SignalConfirmation> SignalConfirmations { get; set; } = default!;
    public DbSet<SignalFollow> SignalFollows { get; set; } = default!;
    public DbSet<Notification> Notifications { get; set; } = default!;
    public DbSet<NotificationPreference> NotificationPreferences { get; set; } = default!;
    public DbSet<Organization> Organizations { get; set; } = default!;
    public DbSet<OrganizationMembership> OrganizationMemberships { get; set; } = default!;
    public DbSet<OrganizationAreaScope> OrganizationAreaScopes { get; set; } = default!;
    public DbSet<OrganizationExport> OrganizationExports { get; set; } = default!;
    public DbSet<InstitutionAction> InstitutionActions { get; set; } = default!;

    // Identity
    public DbSet<IdentityUser> Users { get; set; } = default!;
    public DbSet<IdentityRole> Roles { get; set; } = default!;
    public DbSet<IdentityClaimType> ClaimTypes { get; set; } = default!;
    public DbSet<OrganizationUnit> OrganizationUnits { get; set; } = default!;
    public DbSet<IdentitySecurityLog> SecurityLogs { get; set; } = default!;
    public DbSet<IdentityLinkUser> LinkUsers { get; set; } = default!;
    public DbSet<IdentityUserDelegation> UserDelegations { get; set; } = default!;
    public DbSet<IdentitySession> Sessions { get; set; } = default!;

    // OpenIddict
    public DbSet<OpenIddictApplication> Applications { get; set; } = default!;
    public DbSet<OpenIddictAuthorization> Authorizations { get; set; } = default!;
    public DbSet<OpenIddictScope> Scopes { get; set; } = default!;
    public DbSet<OpenIddictToken> Tokens { get; set; } = default!;

    // Permission management
    public DbSet<PermissionGroupDefinitionRecord> PermissionGroups { get; set; } = default!;
    public DbSet<PermissionDefinitionRecord> Permissions { get; set; } = default!;
    public DbSet<PermissionGrant> PermissionGrants { get; set; } = default!;
    public DbSet<ResourcePermissionGrant> ResourcePermissionGrants { get; set; } = default!;

    // Setting management
    public DbSet<Setting> Settings { get; set; } = default!;
    public DbSet<SettingDefinitionRecord> SettingDefinitionRecords { get; set; } = default!;

    // Tenant management
    public DbSet<Tenant> Tenants { get; set; } = default!;
    public DbSet<TenantConnectionString> TenantConnectionStrings { get; set; } = default!;

    // Audit logging
    public DbSet<AuditLog> AuditLogs { get; set; } = default!;
    public DbSet<AuditLogExcelFile> AuditLogExcelFiles { get; set; } = default!;

    static SinyalioHttpApiHostDbContext()
    {
        AbpModuleTableNames.Configure();
    }

    public SinyalioHttpApiHostDbContext(DbContextOptions<SinyalioHttpApiHostDbContext> options)
        : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.ConfigurePermissionManagement();
        builder.ConfigureSettingManagement();
        builder.ConfigureIdentity();
        builder.ConfigureOpenIddict();
        builder.ConfigureTenantManagement();
        builder.ConfigureAuditLogging();
        builder.ConfigureSinyalio();

        // ABP module tables follow the same PostgreSQL convention as the module: users, permission_grants ...
        builder.ApplySnakeCaseNamingToAllTables();
    }
}
