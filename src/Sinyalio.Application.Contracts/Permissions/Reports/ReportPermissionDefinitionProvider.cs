using Volo.Abp.Authorization.Permissions;

namespace Sinyalio.Permissions.Reports;

public class ReportPermissionDefinitionProvider : SinyalioPermissionDefinitionProvider
{
    public override void Define(IPermissionDefinitionContext context)
    {
        AddFeature(context, ReportPermissions.GroupName, ReportPermissions.Default, ReportPermissions.Manage);
    }
}
