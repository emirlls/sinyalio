using Volo.Abp.Authorization.Permissions;

namespace Sinyalio.Permissions.Categories;

public class CategoryPermissionDefinitionProvider : SinyalioPermissionDefinitionProvider
{
    public override void Define(IPermissionDefinitionContext context)
    {
        AddFeature(context, CategoryPermissions.GroupName, CategoryPermissions.Default, CategoryPermissions.Manage);
    }
}
