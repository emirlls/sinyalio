using System;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Sinyalio.Constants;
using Sinyalio.EntityFrameworkCore;
using Testcontainers.PostgreSql;
using Xunit;

namespace Sinyalio;

/// <summary>
/// One PostGIS container for the whole test run, migrated with the host's migrations: the same schema production gets.
/// </summary>
public class PostgisFixture : IAsyncLifetime
{
    public const string Image = "postgis/postgis:17-3.5";

    /// <summary>Read by <see cref="SinyalioIntegrationTestModule"/> while the ABP application of a test is built.</summary>
    public static string ConnectionString { get; private set; } = string.Empty;

    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder(Image)
        .WithDatabase("sinyalio")
        .WithUsername("sinyalio")
        .WithPassword("sinyalio")
        .Build();

    public async Task InitializeAsync()
    {
        await _container.StartAsync();
        ConnectionString = _container.GetConnectionString();

        await using var dbContext = CreateDbContext();
        await dbContext.Database.MigrateAsync();
    }

    public async Task DisposeAsync()
    {
        await _container.DisposeAsync();
    }

    public SinyalioHttpApiHostDbContext CreateDbContext()
    {
        return CreateDbContext(ConnectionString);
    }

    public static SinyalioHttpApiHostDbContext CreateDbContext(string connectionString)
    {
        var options = new DbContextOptionsBuilder<SinyalioHttpApiHostDbContext>()
            .UseNpgsql(connectionString, npgsql =>
            {
                npgsql.MigrationsHistoryTable(DatabaseConstants.MigrationHistoryTable, DatabaseConstants.MigrationHistorySchema);
                npgsql.UseNetTopologySuite();
            })
            .Options;

        return new SinyalioHttpApiHostDbContext(options);
    }
}

[CollectionDefinition(Name)]
public class PostgisCollection : ICollectionFixture<PostgisFixture>
{
    public const string Name = "PostGIS";
}
