using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Sinyalio.Constants;
using Sinyalio.Entities.Categories;
using Sinyalio.Entities.Areas;
using Sinyalio.Entities.Reports;
using Volo.Abp.EntityFrameworkCore.Modeling;

namespace Sinyalio.Configurations.Reports;

public class ReportConfiguration : IEntityTypeConfiguration<Report>
{
    public void Configure(EntityTypeBuilder<Report> builder)
    {
        builder.ToTable(SinyalioDbProperties.DbTablePrefix + DatabaseConstants.Tables.Reports, SinyalioDbProperties.DbSchema);
        builder.ConfigureByConvention();

        builder.Property(r => r.Title).HasMaxLength(ReportConstants.TitleMaxLength).IsRequired();
        builder.Property(r => r.Description).HasMaxLength(ReportConstants.DescriptionMaxLength).IsRequired();
        builder.Property(r => r.Visibility).HasConversion<string>().HasMaxLength(ReportConstants.EnumMaxLength).IsRequired();
        builder.Property(r => r.Status).HasConversion<string>().HasMaxLength(ReportConstants.EnumMaxLength).IsRequired();
        builder.Property(r => r.ModerationStatus).HasConversion<string>().HasMaxLength(ReportConstants.EnumMaxLength).IsRequired();
        builder.Property(r => r.ModerationReason).HasConversion<string>().HasMaxLength(ReportConstants.EnumMaxLength);
        builder.Property(r => r.ModerationNote).HasMaxLength(ModerationConstants.NoteMaxLength);
        builder.Property(r => r.Location).HasColumnType($"geometry(Point,{AreaConstants.Srid})").IsRequired();
        builder.Property(r => r.PublicLocation).HasColumnType($"geometry(Point,{AreaConstants.Srid})").IsRequired();

        builder.HasIndex(r => new { r.OwnerId, r.Status });
        builder.HasIndex(r => new { r.OwnerId, r.SubmittedAt });
        builder.HasIndex(r => new { r.Status, r.CreationTime });
        builder.HasIndex(r => new { r.CategoryId, r.ObservedAt });
        builder.HasIndex(r => r.Location).HasMethod("gist");
        builder.HasIndex(r => r.PublicLocation).HasMethod("gist");

        builder.HasOne<Category>().WithMany().HasForeignKey(r => r.CategoryId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Category>().WithMany().HasForeignKey(r => r.SubCategoryId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Area>().WithMany().HasForeignKey(r => r.AreaId).OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(r => r.Attachments).WithOne().HasForeignKey(a => a.ReportId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(r => r.Attachments).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
