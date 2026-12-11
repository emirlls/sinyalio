using Sinyalio.Constants;

namespace Sinyalio;

public static class SinyalioDbProperties
{
    public static string DbTablePrefix { get; set; } = string.Empty;

    public static string? DbSchema { get; set; } = DatabaseConstants.SchemaName;

    public const string ConnectionStringName = DatabaseConstants.ConnectionStringName;
}
