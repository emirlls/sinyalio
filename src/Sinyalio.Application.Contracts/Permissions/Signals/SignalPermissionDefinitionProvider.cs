using Volo.Abp.Authorization.Permissions;

namespace Sinyalio.Permissions.Signals;

public class SignalPermissionDefinitionProvider : SinyalioPermissionDefinitionProvider
{
    public override void Define(IPermissionDefinitionContext context)
    {
        AddFeature(context, SignalPermissions.GroupName, SignalPermissions.Default, SignalPermissions.Participate);
    }
}
