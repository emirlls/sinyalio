namespace Sinyalio.Constants;

/// <summary>
/// Business exception codes. Each code is also the localization key in <c>Localization/Sinyalio/*.json</c>.
/// </summary>
public static class ExceptionCodes
{
    private const string Prefix = "Sinyalio:";

    public static class Account
    {
        private const string CodePrefix = $"{Prefix}Account:";
        public const string InvalidEmailConfirmationLink = $"{CodePrefix}001";
        public const string StaffCannotDeleteThemselves = $"{CodePrefix}002";
        public const string WrongPassword = $"{CodePrefix}003";
        public const string LastOrganizationOwner = $"{CodePrefix}004";
    }

    public static class Organization
    {
        private const string CodePrefix = $"{Prefix}Organization:";
        public const string TenantRequired = $"{CodePrefix}001";
        public const string MembershipRequired = $"{CodePrefix}002";
        public const string UserNotFound = $"{CodePrefix}003";
        public const string AlreadyMember = $"{CodePrefix}004";
        public const string LastOwner = $"{CodePrefix}005";
        public const string AreaAlreadyInScope = $"{CodePrefix}006";
        public const string SignalOutOfScope = $"{CodePrefix}007";
        public const string ActionSummaryRequired = $"{CodePrefix}008";
        public const string OwnerRoleReserved = $"{CodePrefix}009";
    }

    public static class Category
    {
        private const string CodePrefix = $"{Prefix}Category:";
        public const string InvalidSlug = $"{CodePrefix}001";
        public const string InvalidMatching = $"{CodePrefix}002";
    }

    public static class Report
    {
        private const string CodePrefix = $"{Prefix}Report:";
        public const string NotEditable = $"{CodePrefix}001";
        public const string NotWithdrawable = $"{CodePrefix}002";
        public const string InvalidObservedAt = $"{CodePrefix}003";
        public const string TooManyAttachments = $"{CodePrefix}004";
        public const string DuplicateAttachment = $"{CodePrefix}005";
        public const string OutsideServiceArea = $"{CodePrefix}006";
        public const string DailyLimitReached = $"{CodePrefix}007";
        public const string InvalidCategory = $"{CodePrefix}008";
        public const string UnsupportedMedia = $"{CodePrefix}009";
        public const string AttachmentTooLarge = $"{CodePrefix}010";
    }

    public static class Moderation
    {
        private const string CodePrefix = $"{Prefix}Moderation:";
        public const string NotPending = $"{CodePrefix}001";
        public const string OwnReport = $"{CodePrefix}002";
        public const string NoteRequired = $"{CodePrefix}003";
        public const string NotPublished = $"{CodePrefix}004";
        public const string NotDecidable = $"{CodePrefix}005";
        public const string AlreadyFlagged = $"{CodePrefix}006";
    }

    public static class Profile
    {
        private const string CodePrefix = $"{Prefix}Profile:";
        public const string NotACity = $"{CodePrefix}001";
    }

    public static class Signal
    {
        private const string CodePrefix = $"{Prefix}Signal:";
        public const string CategoryMismatch = $"{CodePrefix}001";
        public const string NotPublished = $"{CodePrefix}002";
        public const string ObservedInFuture = $"{CodePrefix}003";
    }

    public static class Notification
    {
        private const string CodePrefix = $"{Prefix}Notification:";
        public const string NotFound = $"{CodePrefix}001";
    }
}
