using Sinyalio.Constants;

namespace Sinyalio.Permissions.Organizations;

/// <summary>Platform side: everyone sees the organizations they belong to; administrators create organizations.</summary>
public static class OrganizationPermissions
{
    public const string GroupName = $"{SinyalioPermissions.Prefix}.Organizations";

    /// <summary>See the organizations one belongs to.</summary>
    public const string Default = $"{GroupName}.{PermissionTypes.Default}";

    /// <summary>Create organizations and see them all (platform administrators).</summary>
    public const string Provision = $"{GroupName}.{PermissionTypes.Provision}";
}

/// <summary>Inside an organization: who its members are and what they may do.</summary>
public static class OrganizationMemberPermissions
{
    public const string GroupName = $"{SinyalioPermissions.Prefix}.OrganizationMembers";

    public const string Default = $"{GroupName}.{PermissionTypes.Default}";

    public const string Manage = $"{GroupName}.{PermissionTypes.Manage}";
}

/// <summary>Inside an organization: the areas it may analyse.</summary>
public static class OrganizationAreaPermissions
{
    public const string GroupName = $"{SinyalioPermissions.Prefix}.OrganizationAreas";

    public const string Default = $"{GroupName}.{PermissionTypes.Default}";

    public const string Manage = $"{GroupName}.{PermissionTypes.Manage}";
}

/// <summary>Inside an organization: aggregated, privacy-safe insight and its CSV export.</summary>
public static class OrganizationInsightPermissions
{
    public const string GroupName = $"{SinyalioPermissions.Prefix}.OrganizationInsights";

    public const string Default = $"{GroupName}.{PermissionTypes.Default}";

    public const string Export = $"{GroupName}.{PermissionTypes.Export}";
}

/// <summary>Inside an organization: what it records it is doing about a signal.</summary>
public static class InstitutionActionPermissions
{
    public const string GroupName = $"{SinyalioPermissions.Prefix}.InstitutionActions";

    public const string Default = $"{GroupName}.{PermissionTypes.Default}";

    public const string Manage = $"{GroupName}.{PermissionTypes.Manage}";
}
