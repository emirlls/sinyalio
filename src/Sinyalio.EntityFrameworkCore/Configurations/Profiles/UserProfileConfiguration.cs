using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Sinyalio.Constants;
using Sinyalio.Entities.Areas;
using Sinyalio.Entities.Profiles;
using Volo.Abp.EntityFrameworkCore.Modeling;

namespace Sinyalio.Configurations.Profiles;

public class UserProfileConfiguration : IEntityTypeConfiguration<UserProfile>
{
    public void Configure(EntityTypeBuilder<UserProfile> builder)
    {
        builder.ToTable(SinyalioDbProperties.DbTablePrefix + DatabaseConstants.Tables.UserProfiles, SinyalioDbProperties.DbSchema);
        builder.ConfigureByConvention();
        builder.Property(p => p.Id).ValueGeneratedNever();

        builder.HasOne<Area>().WithMany().HasForeignKey(p => p.CityId).OnDelete(DeleteBehavior.SetNull);
    }
}
