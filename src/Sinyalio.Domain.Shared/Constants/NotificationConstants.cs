namespace Sinyalio.Constants;

public static class NotificationConstants
{
    public const int SubjectMaxLength = 200;
    public const int EnumMaxLength = 32;

    /// <summary>Notifications older than this are removed; the report or signal itself keeps the record.</summary>
    public const int RetentionDays = 90;

    public const int MaxListCount = 50;
    public const int MaxEmailAttempts = 5;
    public const int EmailBatchSize = 20;
    public const int EmailPeriodMilliseconds = 30_000;
    public const int CleanupPeriodMilliseconds = 60 * 60 * 1_000;
    public const string EmailLockName = "Sinyalio:NotificationEmailWorker";
    public const string CleanupLockName = "Sinyalio:NotificationRetentionWorker";
}
