using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Shouldly;
using Xunit;

namespace Sinyalio.Geography;

[Collection(PostgisCollection.Name)]
public class PostgisExtensionTests
{
    private readonly PostgisFixture _database;

    public PostgisExtensionTests(PostgisFixture database)
    {
        _database = database;
    }

    [Fact]
    public async Task Migrations_create_postgis_and_trigram_extensions()
    {
        await using var db = _database.CreateDbContext();

        var postgis = await db.Database.SqlQueryRaw<string>("SELECT postgis_version() AS \"Value\"").SingleAsync();
        var trigram = await db.Database
            .SqlQueryRaw<string>("SELECT extname AS \"Value\" FROM pg_extension WHERE extname = 'pg_trgm'")
            .SingleAsync();

        postgis.ShouldNotBeNullOrWhiteSpace();
        trigram.ShouldBe("pg_trgm");
    }

    [Fact]
    public async Task Geography_distance_is_computed_in_meters()
    {
        await using var db = _database.CreateDbContext();

        // Kadıköy pier to Moda, about 1.3 km apart.
        var meters = await db.Database.SqlQueryRaw<double>(
                "SELECT ST_Distance('SRID=4326;POINT(29.0230 40.9917)'::geography, 'SRID=4326;POINT(29.0265 40.9800)'::geography) AS \"Value\"")
            .SingleAsync();

        meters.ShouldBeInRange(1200, 1500);
    }

    [Fact]
    public async Task Every_table_and_column_is_snake_case()
    {
        await using var db = _database.CreateDbContext();

        var offenders = await db.Database.SqlQueryRaw<string>(
                """
                SELECT table_name || '.' || column_name AS "Value"
                FROM information_schema.columns
                WHERE table_schema IN ('public', 'sinyalio')
                  AND table_name NOT IN ('spatial_ref_sys', 'geography_columns', 'geometry_columns', '__ef_migrations_history')
                  AND (table_name <> lower(table_name) OR column_name <> lower(column_name) OR table_name LIKE 'abp%')
                """)
            .ToListAsync();

        offenders.ShouldBeEmpty();
    }
}
