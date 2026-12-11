namespace Sinyalio.Constants;

public static class DatabaseConstants
{
    public const string ConnectionStringName = "Default";

    public const string SchemaName = "sinyalio";

    public const string MigrationHistoryTable = "__ef_migrations_history";

    /// <summary>
    /// Schema of the migration history, named explicitly: unqualified, PostgreSQL resolves it through search_path
    /// ("$user", public), so a database user called like <see cref="SchemaName"/> would read another copy.
    /// </summary>
    public const string MigrationHistorySchema = "public";

    /// <summary>Unbounded PostgreSQL text column, used for JSON documents and long free text.</summary>
    public const string TextColumnType = "text";

    public static class Tables
    {
        public const string Categories = "categories";
        public const string Areas = "areas";
        public const string Reports = "reports";
        public const string ReportAttachments = "report_attachments";
        public const string ReportEvents = "report_events";

        public const string ModerationCases = "moderation_cases";

        public const string ModerationStandings = "moderation_standings";

        public const string ReportFlags = "report_flags";

        public const string UserProfiles = "user_profiles";

        public const string Signals = "signals";

        public const string SignalReports = "signal_reports";

        public const string SignalEvents = "signal_events";

        public const string SignalConfirmations = "signal_confirmations";

        public const string SignalFollows = "signal_follows";

        public const string Notifications = "notifications";

        public const string NotificationPreferences = "notification_preferences";

        public const string Organizations = "organizations";

        public const string OrganizationMemberships = "organization_memberships";

        public const string OrganizationAreaScopes = "organization_area_scopes";

        public const string OrganizationExports = "organization_exports";

        public const string InstitutionActions = "institution_actions";
    }

    /// <summary>PostgreSQL extensions the model needs: spatial queries and trigram text similarity.</summary>
    public static class Extensions
    {
        public const string PostGis = "postgis";
        public const string Trigram = "pg_trgm";
    }
}
