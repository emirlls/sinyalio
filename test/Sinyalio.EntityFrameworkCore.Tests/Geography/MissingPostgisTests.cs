using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Shouldly;
using Testcontainers.PostgreSql;
using Xunit;

namespace Sinyalio.Geography;

public class MissingPostgisTests
{
    /// <summary>
    /// A plain PostgreSQL server cannot host the model: the very first migration step must fail, instead of creating
    /// tables whose spatial columns or queries would break later.
    /// </summary>
    [Fact]
    public async Task Migrating_a_database_without_postgis_fails_loudly()
    {
        await using var container = new PostgreSqlBuilder().WithImage("postgres:17-alpine").Build();
        await container.StartAsync();

        await using var db = PostgisFixture.CreateDbContext(container.GetConnectionString());

        var exception = await Should.ThrowAsync<PostgresException>(() => db.Database.MigrateAsync());
        exception.MessageText.ShouldContain("postgis");
    }
}
