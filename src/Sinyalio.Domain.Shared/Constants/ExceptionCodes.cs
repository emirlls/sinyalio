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
    }

    public static class Category
    {
        private const string CodePrefix = $"{Prefix}Category:";
        public const string InvalidSlug = $"{CodePrefix}001";
    }
}
