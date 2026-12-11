using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Sinyalio.Constants;
using Sinyalio.Entities.Signals;
using Volo.Abp.EntityFrameworkCore.Modeling;

namespace Sinyalio.Configurations.Signals;

public class SignalFollowConfiguration : IEntityTypeConfiguration<SignalFollow>
{
    public void Configure(EntityTypeBuilder<SignalFollow> builder)
    {
        builder.ToTable(SinyalioDbProperties.DbTablePrefix + DatabaseConstants.Tables.SignalFollows, SinyalioDbProperties.DbSchema);
        builder.ConfigureByConvention();

        builder.HasIndex(f => new { f.SignalId, f.UserId }).IsUnique();
        builder.HasIndex(f => f.UserId);

        builder.HasOne<Signal>().WithMany().HasForeignKey(f => f.SignalId).OnDelete(DeleteBehavior.Cascade);
    }
}
