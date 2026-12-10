using Microsoft.EntityFrameworkCore;
using Volo.Abp.Data;
using Volo.Abp.EntityFrameworkCore;

namespace Sinyalio.EntityFrameworkCore;

[ConnectionStringName(SinyalioDbProperties.ConnectionStringName)]
public class SinyalioDbContext : AbpDbContext<SinyalioDbContext>, ISinyalioDbContext
{
    public SinyalioDbContext(DbContextOptions<SinyalioDbContext> options)
        : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.ConfigureSinyalio();
    }
}
