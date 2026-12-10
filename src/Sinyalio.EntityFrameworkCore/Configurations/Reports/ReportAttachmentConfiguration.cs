using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Sinyalio.Constants;
using Sinyalio.Entities.Reports;
using Volo.Abp.EntityFrameworkCore.Modeling;

namespace Sinyalio.Configurations.Reports;

public class ReportAttachmentConfiguration : IEntityTypeConfiguration<ReportAttachment>
{
    public void Configure(EntityTypeBuilder<ReportAttachment> builder)
    {
        builder.ToTable(SinyalioDbProperties.DbTablePrefix + DatabaseConstants.Tables.ReportAttachments, SinyalioDbProperties.DbSchema);
        builder.ConfigureByConvention();

        builder.Property(a => a.BlobName).HasMaxLength(ReportConstants.BlobNameMaxLength).IsRequired();
        builder.Property(a => a.ContentType).HasMaxLength(ReportConstants.ContentTypeMaxLength).IsRequired();
        builder.Property(a => a.Sha256).HasMaxLength(ReportConstants.Sha256Length).IsFixedLength().IsRequired();

        builder.HasIndex(a => a.ReportId);
        // Finds the same photo across reports (spec §7.4).
        builder.HasIndex(a => a.Sha256);
    }
}
