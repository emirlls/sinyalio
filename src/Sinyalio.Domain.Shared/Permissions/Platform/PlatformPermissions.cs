using Sinyalio.Constants;

namespace Sinyalio.Permissions.Platform;

/// <summary>Platform administration; held by administrators only (they get every defined permission).</summary>
public static class PlatformPermissions
{
    public const string GroupName = $"{SinyalioPermissions.Prefix}.Platform";

    /// <summary>See the platform dashboard: activity, where problems are and moderation.</summary>
    public const string Dashboard = $"{GroupName}.Dashboard";

    /// <summary>See every user account and everything its owner reported, drafts and exact places included.</summary>
    public const string Users = $"{GroupName}.Users";
}
