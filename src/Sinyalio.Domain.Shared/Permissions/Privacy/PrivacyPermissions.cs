using Sinyalio.Constants;

namespace Sinyalio.Permissions.Privacy;

/// <summary>A person's rights over their own data (product spec §13.2).</summary>
public static class PrivacyPermissions
{
    public const string GroupName = $"{SinyalioPermissions.Prefix}.Privacy";

    /// <summary>Download a copy of one's own data.</summary>
    public const string Default = $"{GroupName}.{PermissionTypes.Default}";

    /// <summary>Delete one's own account.</summary>
    public const string Delete = $"{GroupName}.{PermissionTypes.Delete}";
}
