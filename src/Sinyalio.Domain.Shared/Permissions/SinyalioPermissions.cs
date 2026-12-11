using System;
using System.Collections.Generic;
using System.Linq;
using Sinyalio.Permissions.Categories;
using Sinyalio.Permissions.Moderation;
using Sinyalio.Permissions.Platform;
using Sinyalio.Permissions.Privacy;
using Sinyalio.Permissions.Reports;
using Sinyalio.Permissions.Signals;
using Volo.Abp.Reflection;

namespace Sinyalio.Permissions;

/// <summary>
/// Platform-level permissions, one group per feature. Citizen permissions go to every registered user through the
/// default citizen role, moderator permissions to the moderator role and platform permissions to the admin role. Who
/// may act on a given record is still decided by the domain rules.
/// </summary>
public static class SinyalioPermissions
{
    public const string Prefix = "Sinyalio";

    private static readonly Type[] FeaturePermissionTypes = [typeof(ReportPermissions), typeof(SignalPermissions), typeof(ModerationPermissions), typeof(CategoryPermissions), typeof(PrivacyPermissions), typeof(PlatformPermissions)];

    /// <summary>What every registered user needs to report and follow problems.</summary>
    private static readonly string[] CitizenPermissions = [
        ReportPermissions.Default, ReportPermissions.Manage, SignalPermissions.Default, SignalPermissions.Participate,
        PrivacyPermissions.Default, PrivacyPermissions.Delete
    ];

    /// <summary>What moderators need on top of the citizen permissions.</summary>
    private static readonly string[] ModeratorPermissions = [
        ModerationPermissions.Default, ModerationPermissions.Manage, CategoryPermissions.Default, CategoryPermissions.Manage,
        PrivacyPermissions.Default
    ];

    public static IReadOnlyList<string> GetAll()
    {
        return FeaturePermissionTypes
            .SelectMany(ReflectionHelper.GetPublicConstantsRecursively)
            .Where(IsPermissionName)
            .ToList();
    }

    public static IReadOnlyList<string> GetCitizenPermissions()
    {
        return CitizenPermissions;
    }

    public static IReadOnlyList<string> GetModeratorPermissions()
    {
        return ModeratorPermissions;
    }

    /// <summary>Permission names are <c>Sinyalio.{Feature}.{Type}</c>; group names (<c>Sinyalio.{Feature}</c>) are skipped.</summary>
    private static bool IsPermissionName(string name) => name.Count(c => c == '.') == 2;
}
