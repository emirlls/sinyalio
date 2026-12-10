using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Sinyalio.Constants;
using Sinyalio.Entities.Areas;
using Sinyalio.Entities.Organizations;
using Sinyalio.Entities.Signals;
using Volo.Abp.EntityFrameworkCore.Modeling;

namespace Sinyalio.Configurations.Organizations;

public class OrganizationConfiguration : IEntityTypeConfiguration<Organization>
{
    public void Configure(EntityTypeBuilder<Organization> builder)
    {
        builder.ToTable(SinyalioDbProperties.DbTablePrefix + DatabaseConstants.Tables.Organizations, SinyalioDbProperties.DbSchema);
        builder.ConfigureByConvention();
        builder.Property(o => o.Name).IsRequired().HasMaxLength(OrganizationConstants.MaxNameLength);
        builder.Property(o => o.Kind).HasConversion<string>().HasMaxLength(32);
        builder.HasIndex(o => o.TenantId).IsUnique();
    }
}

public class OrganizationMembershipConfiguration : IEntityTypeConfiguration<OrganizationMembership>
{
    public void Configure(EntityTypeBuilder<OrganizationMembership> builder)
    {
        builder.ToTable(SinyalioDbProperties.DbTablePrefix + DatabaseConstants.Tables.OrganizationMemberships, SinyalioDbProperties.DbSchema);
        builder.ConfigureByConvention();
        builder.Property(m => m.Role).HasConversion<string>().HasMaxLength(32);
        builder.HasIndex(m => new { m.TenantId, m.UserId }).IsUnique();
        builder.HasIndex(m => m.UserId);
    }
}

public class OrganizationExportConfiguration : IEntityTypeConfiguration<OrganizationExport>
{
    public void Configure(EntityTypeBuilder<OrganizationExport> builder)
    {
        builder.ToTable(SinyalioDbProperties.DbTablePrefix + DatabaseConstants.Tables.OrganizationExports, SinyalioDbProperties.DbSchema);
        builder.ConfigureByConvention();
        builder.Property(e => e.Filter).IsRequired().HasMaxLength(OrganizationExport.MaxFilterLength);
        builder.HasIndex(e => new { e.TenantId, e.CreationTime });
    }
}

public class InstitutionActionConfiguration : IEntityTypeConfiguration<InstitutionAction>
{
    public void Configure(EntityTypeBuilder<InstitutionAction> builder)
    {
        builder.ToTable(SinyalioDbProperties.DbTablePrefix + DatabaseConstants.Tables.InstitutionActions, SinyalioDbProperties.DbSchema);
        builder.ConfigureByConvention();
        builder.Property(a => a.Status).HasConversion<string>().HasMaxLength(32);
        builder.Property(a => a.PublicSummary).IsRequired().HasMaxLength(OrganizationConstants.MaxPublicSummaryLength);
        builder.Property(a => a.InternalNote).HasMaxLength(OrganizationConstants.MaxInternalNoteLength);
        builder.HasIndex(a => new { a.SignalId, a.CreationTime });
        builder.HasOne<Signal>().WithMany().HasForeignKey(a => a.SignalId).OnDelete(DeleteBehavior.Cascade);
    }
}

public class OrganizationAreaScopeConfiguration : IEntityTypeConfiguration<OrganizationAreaScope>
{
    public void Configure(EntityTypeBuilder<OrganizationAreaScope> builder)
    {
        builder.ToTable(SinyalioDbProperties.DbTablePrefix + DatabaseConstants.Tables.OrganizationAreaScopes, SinyalioDbProperties.DbSchema);
        builder.ConfigureByConvention();
        builder.HasIndex(s => new { s.TenantId, s.AreaId }).IsUnique();
        builder.HasOne<Area>().WithMany().HasForeignKey(s => s.AreaId).OnDelete(DeleteBehavior.Restrict);
    }
}
