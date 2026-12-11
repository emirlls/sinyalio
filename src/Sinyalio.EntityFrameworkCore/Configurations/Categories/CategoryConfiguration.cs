using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Sinyalio.Constants;
using Sinyalio.Entities.Categories;
using Volo.Abp.EntityFrameworkCore.Modeling;

namespace Sinyalio.Configurations.Categories;

public class CategoryConfiguration : IEntityTypeConfiguration<Category>
{
    public void Configure(EntityTypeBuilder<Category> builder)
    {
        builder.ToTable(SinyalioDbProperties.DbTablePrefix + DatabaseConstants.Tables.Categories, SinyalioDbProperties.DbSchema);
        builder.ConfigureByConvention();

        builder.Property(c => c.Slug).HasMaxLength(CategoryConstants.SlugMaxLength).IsRequired();
        builder.Property(c => c.Icon).HasMaxLength(CategoryConstants.IconMaxLength).IsRequired();
        builder.Property(c => c.Name).HasMaxLength(CategoryConstants.NameMaxLength).IsRequired();
        builder.Property(c => c.NameEn).HasMaxLength(CategoryConstants.NameMaxLength);

        builder.HasIndex(c => c.Slug).IsUnique();
        builder.HasOne<Category>().WithMany().HasForeignKey(c => c.ParentId).OnDelete(DeleteBehavior.Restrict);
    }
}
