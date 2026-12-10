using System;
using System.Linq;
using System.Threading.Tasks;
using Sinyalio.Enums;
using Sinyalio.Permissions;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.DependencyInjection;
using Volo.Abp.PermissionManagement;

namespace Sinyalio.Organizations;

/// <summary>
/// Keeps a member's permissions inside the current organization tenant in step with their role: users are global,
/// so organization permissions are granted to the user within the tenant (career-pilot pattern).
/// </summary>
public class OrganizationPermissionSync : ITransientDependency
{
    private readonly IPermissionManager _permissionManager;

    public OrganizationPermissionSync(IPermissionManager permissionManager)
    {
        _permissionManager = permissionManager;
    }

    /// <param name="role">The member's role; null takes every organization permission away.</param>
    public async Task SyncAsync(Guid userId, OrganizationRole? role)
    {
        var granted = role is null ? [] : SinyalioPermissions.GetOrganizationRolePermissions(role.Value).ToHashSet();
        foreach (var permission in SinyalioPermissions.GetAllOrganizationRolePermissions())
        {
            await _permissionManager.SetAsync(permission, UserPermissionValueProvider.ProviderName, userId.ToString(), granted.Contains(permission));
        }
    }
}
