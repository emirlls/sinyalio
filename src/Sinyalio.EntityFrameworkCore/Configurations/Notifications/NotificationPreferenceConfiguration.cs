using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Sinyalio.Constants;
using Sinyalio.Entities.Notifications;
using Volo.Abp.EntityFrameworkCore.Modeling;

namespace Sinyalio.Configurations.Notifications;

public class NotificationPreferenceConfiguration : IEntityTypeConfiguration<NotificationPreference>
{
    public void Configure(EntityTypeBuilder<NotificationPreference> builder)
    {
        builder.ToTable(SinyalioDbProperties.DbTablePrefix + DatabaseConstants.Tables.NotificationPreferences, SinyalioDbProperties.DbSchema);
        builder.ConfigureByConvention();
        builder.Property(p => p.Id).ValueGeneratedNever();
    }
}
