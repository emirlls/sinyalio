using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Sinyalio.Constants;
using Sinyalio.Entities.Moderation;
using Sinyalio.Entities.Reports;
using Volo.Abp.EntityFrameworkCore.Modeling;

namespace Sinyalio.Configurations.Moderation;

public class ModerationCaseConfiguration : IEntityTypeConfiguration<ModerationCase>
{
    public void Configure(EntityTypeBuilder<ModerationCase> builder)
    {
        builder.ToTable(SinyalioDbProperties.DbTablePrefix + DatabaseConstants.Tables.ModerationCases, SinyalioDbProperties.DbSchema);
        builder.ConfigureByConvention();

        builder.Property(c => c.Status).HasConversion<string>().HasMaxLength(ReportConstants.EnumMaxLength).IsRequired();
        builder.Property(c => c.Decision).HasConversion<string>().HasMaxLength(ReportConstants.EnumMaxLength);
        builder.Property(c => c.Reason).HasConversion<string>().HasMaxLength(ReportConstants.EnumMaxLength);
        builder.Property(c => c.Note).HasMaxLength(ModerationConstants.NoteMaxLength);
        // Flags combine, so they are stored as their number.
        builder.Property(c => c.Reasons).IsRequired();
        builder.Property(c => c.Priority).HasConversion<string>().HasMaxLength(ReportConstants.EnumMaxLength).IsRequired();

        // At most one submission of a report waits for a decision at a time.
        builder.HasIndex(c => c.ReportId).IsUnique().HasFilter("status = 'Open'").HasDatabaseName("ix_moderation_cases_open_report_id");
        builder.HasIndex(c => new { c.ReportId, c.CreationTime });
        builder.HasIndex(c => new { c.Status, c.CreationTime });

        builder.HasOne<Report>().WithMany().HasForeignKey(c => c.ReportId).OnDelete(DeleteBehavior.Restrict);
    }
}

public class ModerationStandingConfiguration : IEntityTypeConfiguration<ModerationStanding>
{
    public void Configure(EntityTypeBuilder<ModerationStanding> builder)
    {
        builder.ToTable(SinyalioDbProperties.DbTablePrefix + DatabaseConstants.Tables.ModerationStandings, SinyalioDbProperties.DbSchema);
        builder.ConfigureByConvention();
        builder.Property(s => s.Id).ValueGeneratedNever();
        builder.HasIndex(s => s.OnProbation).HasFilter("on_probation");
    }
}

public class ReportFlagConfiguration : IEntityTypeConfiguration<ReportFlag>
{
    public void Configure(EntityTypeBuilder<ReportFlag> builder)
    {
        builder.ToTable(SinyalioDbProperties.DbTablePrefix + DatabaseConstants.Tables.ReportFlags, SinyalioDbProperties.DbSchema);
        builder.ConfigureByConvention();

        builder.Property(f => f.Reason).HasConversion<string>().HasMaxLength(ReportConstants.EnumMaxLength).IsRequired();
        builder.Property(f => f.Note).HasMaxLength(ModerationConstants.FlagNoteMaxLength);

        // A person flags a report once until a moderator decides; the decision deletes the flags.
        builder.HasIndex(f => new { f.ReportId, f.UserId }).IsUnique();

        builder.HasOne<Report>().WithMany().HasForeignKey(f => f.ReportId).OnDelete(DeleteBehavior.Cascade);
    }
}
