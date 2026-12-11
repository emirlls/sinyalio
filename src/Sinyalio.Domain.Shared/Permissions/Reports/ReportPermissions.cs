using Sinyalio.Constants;

namespace Sinyalio.Permissions.Reports;

public static class ReportPermissions
{
    public const string GroupName = $"{SinyalioPermissions.Prefix}.Reports";

    /// <summary>See the user's own reports.</summary>
    public const string Default = $"{GroupName}.{PermissionTypes.Default}";

    /// <summary>Draft, submit, withdraw and delete the user's own reports and their photos.</summary>
    public const string Manage = $"{GroupName}.{PermissionTypes.Manage}";
}
