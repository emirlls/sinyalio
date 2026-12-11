using System;
using System.Collections.Generic;
using System.Linq;
using Sinyalio.Permissions.Categories;
using Sinyalio.Enums;
using Sinyalio.Permissions.Moderation;
using Sinyalio.Permissions.Organizations;
using Sinyalio.Permissions.Platform;
using Sinyalio.Permissions.Privacy;
using Sinyalio.Permissions.Reports;
using Sinyalio.Permissions.Signals;
using Volo.Abp.Reflection;

namespace Sinyalio.Permissions;

/// <summary>
/// Platform-level permissions, one group per feature. Citizen permissions go to every registered user through the
/// default citizen role, moderator permissions to the moderator role; organization permissions are granted per tenant
/// from the member's organization role. Who may act on a given record is still decided by the domain rules.
/// </summary>
public static class SinyalioPermissions
{
    public const string Prefix = "Sinyalio";

    private static readonly Type[] FeaturePermissionTypes = [typeof(ReportPermissions), typeof(SignalPermissions), typeof(ModerationPermissions), typeof(CategoryPermissions), typeof(PrivacyPermissions), typeof(OrganizationPermissions),
        typeof(OrganizationMemberPermissions), typeof(OrganizationAreaPermissions), typeof(OrganizationInsightPermissions),
        typeof(InstitutionActionPermissions), typeof(PlatformPermissions)];

    /// <summary>What every registered user needs to report and follow problems.</summary>
    private static readonly string[] CitizenPermissions = [
        ReportPermissions.Default, ReportPermissions.Manage, SignalPermissions.Default, SignalPermissions.Participate,
        PrivacyPermissions.Default, PrivacyPermissions.Delete, OrganizationPermissions.Default
    ];

    /// <summary>What moderators need on top of the citizen permissions.</summary>
    private static readonly string[] ModeratorPermissions = [
        ModerationPermissions.Default, ModerationPermissions.Manage, CategoryPermissions.Default, CategoryPermissions.Manage,
        PrivacyPermissions.Default, OrganizationPermissions.Default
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

    /// <summary>Permissions granted inside an organization tenant for the member's role (product spec §4.2).</summary>
    public static IReadOnlyList<string> GetOrganizationRolePermissions(OrganizationRole role)
    {
        string[] reader =
        [
            OrganizationMemberPermissions.Default, OrganizationAreaPermissions.Default, OrganizationInsightPermissions.Default,
            InstitutionActionPermissions.Default
        ];
        string[] analyst = [.. reader, OrganizationInsightPermissions.Export, InstitutionActionPermissions.Manage];
        return role switch
        {
            OrganizationRole.Owner or OrganizationRole.Admin =>
                [.. analyst, OrganizationMemberPermissions.Manage, OrganizationAreaPermissions.Manage],
            OrganizationRole.Analyst => analyst,
            OrganizationRole.Viewer => reader,
            _ => []
        };
    }

    /// <summary>Every permission any organization role can hold; removed from a member who leaves.</summary>
    public static IReadOnlyList<string> GetAllOrganizationRolePermissions() =>
        GetOrganizationRolePermissions(OrganizationRole.Owner);

    /// <summary>Permission names are <c>Sinyalio.{Feature}.{Type}</c>; group names (<c>Sinyalio.{Feature}</c>) are skipped.</summary>
    private static bool IsPermissionName(string name) => name.Count(c => c == '.') == 2;
}
