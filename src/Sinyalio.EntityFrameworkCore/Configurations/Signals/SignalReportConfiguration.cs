using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Sinyalio.Constants;
using Sinyalio.Entities.Reports;
using Sinyalio.Entities.Signals;
using Volo.Abp.EntityFrameworkCore.Modeling;

namespace Sinyalio.Configurations.Signals;

public class SignalReportConfiguration : IEntityTypeConfiguration<SignalReport>
{
    public void Configure(EntityTypeBuilder<SignalReport> builder)
    {
        builder.ToTable(SinyalioDbProperties.DbTablePrefix + DatabaseConstants.Tables.SignalReports, SinyalioDbProperties.DbSchema);
        builder.ConfigureByConvention();

        builder.Property(l => l.LinkType).HasConversion<string>().HasMaxLength(ReportConstants.EnumMaxLength).IsRequired();

        // A report counts towards one signal at a time; switched-off links stay as history.
        builder.HasIndex(l => l.ReportId).IsUnique().HasFilter("is_active").HasDatabaseName("ix_signal_reports_active_report_id");
        builder.HasIndex(l => new { l.SignalId, l.IsActive });

        builder.HasOne<Signal>().WithMany().HasForeignKey(l => l.SignalId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Report>().WithMany().HasForeignKey(l => l.ReportId).OnDelete(DeleteBehavior.Restrict);
    }
}
