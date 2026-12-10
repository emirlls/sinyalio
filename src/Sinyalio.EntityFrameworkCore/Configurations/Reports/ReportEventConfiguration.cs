using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Sinyalio.Constants;
using Sinyalio.Entities.Reports;
using Volo.Abp.EntityFrameworkCore.Modeling;

namespace Sinyalio.Configurations.Reports;

public class ReportEventConfiguration : IEntityTypeConfiguration<ReportEvent>
{
    public void Configure(EntityTypeBuilder<ReportEvent> builder)
    {
        builder.ToTable(SinyalioDbProperties.DbTablePrefix + DatabaseConstants.Tables.ReportEvents, SinyalioDbProperties.DbSchema);
        builder.ConfigureByConvention();

        builder.Property(e => e.Type).HasConversion<string>().HasMaxLength(ReportConstants.EnumMaxLength).IsRequired();
        builder.HasIndex(e => new { e.ReportId, e.OccurredAt });
        builder.HasOne<Report>().WithMany().HasForeignKey(e => e.ReportId).OnDelete(DeleteBehavior.Cascade);
    }
}
