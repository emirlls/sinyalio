using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Sinyalio.Constants;
using Sinyalio.Entities.Notifications;
using Volo.Abp.EntityFrameworkCore.Modeling;

namespace Sinyalio.Configurations.Notifications;

public class NotificationConfiguration : IEntityTypeConfiguration<Notification>
{
    public void Configure(EntityTypeBuilder<Notification> builder)
    {
        builder.ToTable(SinyalioDbProperties.DbTablePrefix + DatabaseConstants.Tables.Notifications, SinyalioDbProperties.DbSchema);
        builder.ConfigureByConvention();

        builder.Property(n => n.Type).HasConversion<string>().HasMaxLength(NotificationConstants.EnumMaxLength).IsRequired();
        builder.Property(n => n.SignalStatus).HasConversion<string>().HasMaxLength(NotificationConstants.EnumMaxLength);
        builder.Property(n => n.EmailStatus).HasConversion<string>().HasMaxLength(NotificationConstants.EnumMaxLength).IsRequired();
        builder.Property(n => n.Subject).HasMaxLength(NotificationConstants.SubjectMaxLength);

        builder.HasIndex(n => new { n.UserId, n.CreationTime }).IsDescending(false, true);
        // The mail worker's queue stays small however many notifications there are.
        builder.HasIndex(n => n.CreationTime).HasFilter("email_status = 'Pending'").HasDatabaseName("ix_notifications_pending_email");
    }
}
