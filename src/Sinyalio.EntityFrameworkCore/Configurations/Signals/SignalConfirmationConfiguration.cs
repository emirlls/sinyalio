using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Sinyalio.Constants;
using Sinyalio.Entities.Signals;
using Volo.Abp.EntityFrameworkCore.Modeling;

namespace Sinyalio.Configurations.Signals;

public class SignalConfirmationConfiguration : IEntityTypeConfiguration<SignalConfirmation>
{
    public void Configure(EntityTypeBuilder<SignalConfirmation> builder)
    {
        builder.ToTable(SinyalioDbProperties.DbTablePrefix + DatabaseConstants.Tables.SignalConfirmations, SinyalioDbProperties.DbSchema);
        builder.ConfigureByConvention();

        builder.Property(c => c.Type).HasConversion<string>().HasMaxLength(ReportConstants.EnumMaxLength).IsRequired();
        builder.Property(c => c.Comment).HasMaxLength(SignalConstants.ConfirmationCommentMaxLength);

        // One answer per person and signal; a later one replaces it.
        builder.HasIndex(c => new { c.SignalId, c.UserId }).IsUnique();
        builder.HasIndex(c => c.UserId);

        builder.HasOne<Signal>().WithMany().HasForeignKey(c => c.SignalId).OnDelete(DeleteBehavior.Cascade);
    }
}
