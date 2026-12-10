using Sinyalio.Constants;
using Sinyalio.Extensions;
using Microsoft.EntityFrameworkCore;
using Volo.Abp;

namespace Sinyalio.EntityFrameworkCore;

public static class SinyalioDbContextModelCreatingExtensions
{
    /// <summary>
    /// Maps the module's entities. Call it from any DbContext that hosts the module (the module's own
    /// context, a host's migrations context ...) to get an identical model everywhere.
    /// </summary>
    public static void ConfigureSinyalio(this ModelBuilder builder)
    {
        Check.NotNull(builder, nameof(builder));

        // Spatial queries (report locations, area boundaries) and trigram text similarity (matching suggestions).
        builder.HasPostgresExtension(DatabaseConstants.Extensions.PostGis);
        builder.HasPostgresExtension(DatabaseConstants.Extensions.Trigram);

        builder.ApplyConfigurationsFromAssembly(typeof(SinyalioDbContext).Assembly);
        builder.ApplySnakeCaseNaming(SinyalioDbProperties.DbSchema);
    }
}
