using Volo.Abp.Authorization.Permissions;

namespace Sinyalio.Permissions.Platform;

public class PlatformPermissionDefinitionProvider : SinyalioPermissionDefinitionProvider
{
    public override void Define(IPermissionDefinitionContext context)
    {
        AddFeature(context, PlatformPermissions.GroupName, PlatformPermissions.Dashboard, PlatformPermissions.Users);
    }
}
