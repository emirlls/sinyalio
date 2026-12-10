using Sinyalio.Constants;

namespace Sinyalio.Permissions.Categories;

public static class CategoryPermissions
{
    public const string GroupName = $"{SinyalioPermissions.Prefix}.Categories";

    /// <summary>See how each category matches reports to signals.</summary>
    public const string Default = $"{GroupName}.{PermissionTypes.Default}";

    /// <summary>Change a category's matching range.</summary>
    public const string Manage = $"{GroupName}.{PermissionTypes.Manage}";
}
