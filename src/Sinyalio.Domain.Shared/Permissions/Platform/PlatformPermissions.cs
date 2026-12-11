using Sinyalio.Constants;

namespace Sinyalio.Permissions.Platform;

/// <summary>Platform administration; held by administrators only (they get every defined permission).</summary>
public static class PlatformPermissions
{
    public const string GroupName = $"{SinyalioPermissions.Prefix}.Platform";

    /// <summary>See the platform dashboard: activity, moderation and organizations.</summary>
    public const string Dashboard = $"{GroupName}.Dashboard";
}
