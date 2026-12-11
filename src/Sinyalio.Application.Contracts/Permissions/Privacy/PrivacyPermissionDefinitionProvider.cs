using Volo.Abp.Authorization.Permissions;

namespace Sinyalio.Permissions.Privacy;

public class PrivacyPermissionDefinitionProvider : SinyalioPermissionDefinitionProvider
{
    public override void Define(IPermissionDefinitionContext context)
    {
        AddFeature(context, PrivacyPermissions.GroupName, PrivacyPermissions.Default, PrivacyPermissions.Delete);
    }
}
