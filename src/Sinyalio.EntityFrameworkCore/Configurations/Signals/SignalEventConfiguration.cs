using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Sinyalio.Constants;
using Sinyalio.Entities.Signals;
using Volo.Abp.EntityFrameworkCore.Modeling;

namespace Sinyalio.Configurations.Signals;

public class SignalEventConfiguration : IEntityTypeConfiguration<SignalEvent>
{
    public void Configure(EntityTypeBuilder<SignalEvent> builder)
    {
        builder.ToTable(SinyalioDbProperties.DbTablePrefix + DatabaseConstants.Tables.SignalEvents, SinyalioDbProperties.DbSchema);
        builder.ConfigureByConvention();

        builder.Property(e => e.Type).HasConversion<string>().HasMaxLength(ReportConstants.EnumMaxLength).IsRequired();
        builder.HasIndex(e => new { e.SignalId, e.OccurredAt });

        builder.HasOne<Signal>().WithMany().HasForeignKey(e => e.SignalId).OnDelete(DeleteBehavior.Restrict);
    }
}
