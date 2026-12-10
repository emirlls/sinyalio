namespace Sinyalio.Constants;

public static class DatabaseConstants
{
    public const string ConnectionStringName = "Default";

    public const string SchemaName = "sinyalio";

    public const string MigrationHistoryTable = "__ef_migrations_history";

    /// <summary>Unbounded PostgreSQL text column, used for JSON documents and long free text.</summary>
    public const string TextColumnType = "text";

    public static class Tables
    {
        public const string Categories = "categories";
        public const string Areas = "areas";
        public const string Reports = "reports";
        public const string ReportAttachments = "report_attachments";
        public const string ReportEvents = "report_events";
    }

    /// <summary>PostgreSQL extensions the model needs: spatial queries and trigram text similarity.</summary>
    public static class Extensions
    {
        public const string PostGis = "postgis";
        public const string Trigram = "pg_trgm";
    }
}
