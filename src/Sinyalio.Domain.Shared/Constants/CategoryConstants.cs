namespace Sinyalio.Constants;

public static class CategoryConstants
{
    public const int SlugMaxLength = 64;
    public const int IconMaxLength = 64;

    /// <summary>Bounds of a category's own matching range (spec §7.1: thresholds per category).</summary>
    public const double MinMatchRadiusMeters = 25;
    public const double MaxMatchRadiusMeters = 5000;
    public const int MinMatchWindowDays = 1;
    public const int MaxMatchWindowDays = 90;

    /// <summary>Lower-case ASCII words joined by single hyphens; it also forms the localization key.</summary>
    public const string SlugPattern = "^[a-z0-9]+(-[a-z0-9]+)*$";

    /// <summary>Localization key of a category's name: <c>Category:{slug}</c>.</summary>
    public static string NameKey(string slug) => $"Category:{slug}";
}
