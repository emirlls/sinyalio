namespace Sinyalio.Constants;

public static class CategoryConstants
{
    public const int SlugMaxLength = 64;
    public const int IconMaxLength = 64;
    public const int NameMaxLength = 64;

    /// <summary>Lucide icon names: lower-case words joined by hyphens.</summary>
    public const string IconPattern = "^[a-z0-9]+(-[a-z0-9]+)*$";

    /// <summary>Bounds of a category's own matching range (spec §7.1: thresholds per category).</summary>
    public const double MinMatchRadiusMeters = 25;
    public const double MaxMatchRadiusMeters = 5000;
    public const int MinMatchWindowDays = 1;
    public const int MaxMatchWindowDays = 90;

    /// <summary>Lower-case ASCII words joined by single hyphens; made from the Turkish name and never changed.</summary>
    public const string SlugPattern = "^[a-z0-9]+(-[a-z0-9]+)*$";

    /// <summary>Gap between neighbours' sort orders, so one can later be placed between two.</summary>
    public const int SortOrderStep = 10;
}
