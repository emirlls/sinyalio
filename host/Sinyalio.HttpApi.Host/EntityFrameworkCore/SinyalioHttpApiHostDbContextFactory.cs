using System;
using System.IO;
using Sinyalio.Constants;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;

namespace Sinyalio.EntityFrameworkCore;

/// <summary>Used by <c>dotnet ef</c> only. The connection string comes from configuration or <c>ConnectionStrings__Default</c>.</summary>
public class SinyalioHttpApiHostDbContextFactory : IDesignTimeDbContextFactory<SinyalioHttpApiHostDbContext>
{
    public SinyalioHttpApiHostDbContext CreateDbContext(string[] args)
    {
        var configuration = BuildConfiguration();
        var connectionString = configuration.GetConnectionString(SinyalioDbProperties.ConnectionStringName);
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException("Set ConnectionStrings__Default before creating or applying migrations.");
        }

        var builder = new DbContextOptionsBuilder<SinyalioHttpApiHostDbContext>()
            .UseNpgsql(connectionString, npgsql =>
            {
                npgsql.MigrationsHistoryTable(DatabaseConstants.MigrationHistoryTable, DatabaseConstants.MigrationHistorySchema);
                npgsql.UseNetTopologySuite();
            });

        return new SinyalioHttpApiHostDbContext(builder.Options);
    }

    private static IConfigurationRoot BuildConfiguration()
    {
        var environment = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT");

        return new ConfigurationBuilder()
            .SetBasePath(Directory.GetCurrentDirectory())
            .AddJsonFile("appsettings.json", optional: false)
            .AddJsonFile($"appsettings.{environment}.json", optional: true)
            .AddEnvironmentVariables()
            .Build();
    }
}
