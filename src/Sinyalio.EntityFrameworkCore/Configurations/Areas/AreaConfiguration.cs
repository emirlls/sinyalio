using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Sinyalio.Constants;
using Sinyalio.Entities.Areas;
using Volo.Abp.EntityFrameworkCore.Modeling;

namespace Sinyalio.Configurations.Areas;

public class AreaConfiguration : IEntityTypeConfiguration<Area>
{
    public void Configure(EntityTypeBuilder<Area> builder)
    {
        builder.ToTable(SinyalioDbProperties.DbTablePrefix + DatabaseConstants.Tables.Areas, SinyalioDbProperties.DbSchema);
        builder.ConfigureByConvention();

        builder.Property(a => a.Type).HasConversion<string>().HasMaxLength(AreaConstants.TypeMaxLength).IsRequired();
        builder.Property(a => a.Name).HasMaxLength(AreaConstants.NameMaxLength).IsRequired();
        builder.Property(a => a.SearchName).HasMaxLength(AreaConstants.NameMaxLength).IsRequired();
        builder.Property(a => a.DisplayPath).HasMaxLength(AreaConstants.DisplayPathMaxLength).IsRequired();
        builder.Property(a => a.ExternalCode).HasMaxLength(AreaConstants.ExternalCodeMaxLength).IsRequired();
        builder.Property(a => a.CountryCode).HasMaxLength(AreaConstants.CountryCodeLength).IsFixedLength().IsRequired();
        builder.Property(a => a.Boundary).HasColumnType($"geometry(MultiPolygon,{AreaConstants.Srid})");
        builder.Property(a => a.Center).HasColumnType($"geometry(Point,{AreaConstants.Srid})");

        builder.HasIndex(a => a.ExternalCode).IsUnique();
        builder.HasIndex(a => a.ParentId);
        builder.HasIndex(a => a.Boundary).HasMethod("gist");
        // Substring search on names ("%text%") uses the trigram index.
        builder.HasIndex(a => a.SearchName).HasMethod("gin").HasOperators("gin_trgm_ops");
        builder.HasOne<Area>().WithMany().HasForeignKey(a => a.ParentId).OnDelete(DeleteBehavior.Restrict);
    }
}
