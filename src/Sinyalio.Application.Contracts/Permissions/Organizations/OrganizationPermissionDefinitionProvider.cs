using Volo.Abp.Authorization.Permissions;
using Volo.Abp.MultiTenancy;

namespace Sinyalio.Permissions.Organizations;

public class OrganizationPermissionDefinitionProvider : SinyalioPermissionDefinitionProvider
{
    public override void Define(IPermissionDefinitionContext context)
    {
        var platform = AddFeature(context, OrganizationPermissions.GroupName, OrganizationPermissions.Default, OrganizationPermissions.Provision);
        platform.MultiTenancySide = MultiTenancySides.Host;
        foreach (var child in platform.Children)
        {
            child.MultiTenancySide = MultiTenancySides.Host;
        }

        AddFeature(context, OrganizationMemberPermissions.GroupName, OrganizationMemberPermissions.Default, OrganizationMemberPermissions.Manage);
        AddFeature(context, OrganizationAreaPermissions.GroupName, OrganizationAreaPermissions.Default, OrganizationAreaPermissions.Manage);
        AddFeature(context, OrganizationInsightPermissions.GroupName, OrganizationInsightPermissions.Default, OrganizationInsightPermissions.Export);
        AddFeature(context, InstitutionActionPermissions.GroupName, InstitutionActionPermissions.Default, InstitutionActionPermissions.Manage);
    }
}
