using Volo.Abp.Authorization.Permissions;

namespace Sinyalio.Permissions.Moderation;

public class ModerationPermissionDefinitionProvider : SinyalioPermissionDefinitionProvider
{
    public override void Define(IPermissionDefinitionContext context)
    {
        AddFeature(context, ModerationPermissions.GroupName, ModerationPermissions.Default, ModerationPermissions.Manage);
    }
}
