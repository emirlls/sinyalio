namespace Sinyalio.Constants;

public static class CategoryConstants
{
    public const int SlugMaxLength = 64;
    public const int IconMaxLength = 64;

    /// <summary>Lower-case ASCII words joined by single hyphens; it also forms the localization key.</summary>
    public const string SlugPattern = "^[a-z0-9]+(-[a-z0-9]+)*$";

    /// <summary>Localization key of a category's name: <c>Category:{slug}</c>.</summary>
    public static string NameKey(string slug) => $"Category:{slug}";
}
