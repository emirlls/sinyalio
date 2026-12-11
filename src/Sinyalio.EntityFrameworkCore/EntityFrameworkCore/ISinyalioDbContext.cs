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

/// <summary>
/// Repositories depend on this interface rather than the concrete context, so a host application can
/// merge the module into its own DbContext with <c>[ReplaceDbContext(typeof(ISinyalioDbContext))]</c>.
/// </summary>
[ConnectionStringName(SinyalioDbProperties.ConnectionStringName)]
public interface ISinyalioDbContext : IEfCoreDbContext
{
    DbSet<Category> Categories { get; }

    DbSet<Area> Areas { get; }

    DbSet<Report> Reports { get; }

    DbSet<ReportEvent> ReportEvents { get; }

    DbSet<ModerationCase> ModerationCases { get; }

    DbSet<ModerationStanding> ModerationStandings { get; }

    DbSet<ReportFlag> ReportFlags { get; }

    DbSet<UserProfile> UserProfiles { get; }

    DbSet<Signal> Signals { get; }

    DbSet<SignalReport> SignalReports { get; }

    DbSet<SignalEvent> SignalEvents { get; }
    DbSet<SignalConfirmation> SignalConfirmations { get; }
    DbSet<SignalFollow> SignalFollows { get; }
    DbSet<Notification> Notifications { get; }
    DbSet<NotificationPreference> NotificationPreferences { get; }
    DbSet<Organization> Organizations { get; }
    DbSet<OrganizationMembership> OrganizationMemberships { get; }
    DbSet<OrganizationAreaScope> OrganizationAreaScopes { get; }
    DbSet<OrganizationExport> OrganizationExports { get; }
    DbSet<InstitutionAction> InstitutionActions { get; }
}
