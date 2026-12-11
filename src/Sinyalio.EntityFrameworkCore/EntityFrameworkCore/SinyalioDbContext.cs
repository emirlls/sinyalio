using Sinyalio.Entities.Organizations;
using Microsoft.EntityFrameworkCore;
using Sinyalio.Entities.Areas;
using Sinyalio.Entities.Categories;
using Sinyalio.Entities.Moderation;
using Sinyalio.Entities.Profiles;
using Sinyalio.Entities.Notifications;
using Sinyalio.Entities.Reports;
using Sinyalio.Entities.Signals;
using Volo.Abp.Data;
using Volo.Abp.EntityFrameworkCore;

namespace Sinyalio.EntityFrameworkCore;

[ConnectionStringName(SinyalioDbProperties.ConnectionStringName)]
public class SinyalioDbContext : AbpDbContext<SinyalioDbContext>, ISinyalioDbContext
{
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

    public SinyalioDbContext(DbContextOptions<SinyalioDbContext> options)
        : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.ConfigureSinyalio();
    }
}
