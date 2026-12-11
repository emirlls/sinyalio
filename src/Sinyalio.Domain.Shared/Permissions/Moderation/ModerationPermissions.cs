using Sinyalio.Constants;

namespace Sinyalio.Permissions.Moderation;

public static class ModerationPermissions
{
    public const string GroupName = $"{SinyalioPermissions.Prefix}.Moderation";

    /// <summary>See the moderation queue and the reports in it, exact place and photos included.</summary>
    public const string Default = $"{GroupName}.{PermissionTypes.Default}";

    /// <summary>Approve, reject or send back reports.</summary>
    public const string Manage = $"{GroupName}.{PermissionTypes.Manage}";
}
