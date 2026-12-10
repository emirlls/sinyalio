using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Sinyalio.Constants;
using Sinyalio.Entities.Areas;
using Sinyalio.Entities.Categories;
using Sinyalio.Entities.Signals;
using Volo.Abp.EntityFrameworkCore.Modeling;

namespace Sinyalio.Configurations.Signals;

public class SignalConfiguration : IEntityTypeConfiguration<Signal>
{
    public void Configure(EntityTypeBuilder<Signal> builder)
    {
        builder.ToTable(SinyalioDbProperties.DbTablePrefix + DatabaseConstants.Tables.Signals, SinyalioDbProperties.DbSchema);
        builder.ConfigureByConvention();

        builder.Property(s => s.Title).HasMaxLength(SignalConstants.TitleMaxLength).IsRequired();
        builder.Property(s => s.Summary).HasMaxLength(SignalConstants.SummaryMaxLength);
        builder.Property(s => s.Center).HasColumnType($"geometry(Point,{AreaConstants.Srid})").IsRequired();
        builder.Property(s => s.Status).HasConversion<string>().HasMaxLength(ReportConstants.EnumMaxLength).IsRequired();
        builder.Property(s => s.InstitutionStatus).HasConversion<string>().HasMaxLength(ReportConstants.EnumMaxLength).IsRequired();

        builder.HasIndex(s => s.Center).HasMethod("gist");
        builder.HasIndex(s => new { s.IsPublished, s.LastObservedAt });
        builder.HasIndex(s => new { s.CategoryId, s.LastObservedAt });

        builder.HasOne<Category>().WithMany().HasForeignKey(s => s.CategoryId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Area>().WithMany().HasForeignKey(s => s.AreaId).OnDelete(DeleteBehavior.Restrict);
    }
}
