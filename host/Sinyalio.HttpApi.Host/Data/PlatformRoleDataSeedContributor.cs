using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using Sinyalio.Constants;
using Sinyalio.Permissions;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Guids;
using Volo.Abp.Identity;
using Volo.Abp.MultiTenancy;
using Volo.Abp.PermissionManagement;
using Volo.Abp.Uow;
using IdentityRole = Volo.Abp.Identity.IdentityRole;

namespace Sinyalio.Data;

/// <summary>
/// Creates the platform roles and grants their permissions: <c>citizen</c>, the default role every registered user
/// gets, and <c>moderator</c>, assigned by an administrator. Administration permissions stay with ABP's <c>admin</c>
/// role (the platform administrator); organization permissions are granted per tenant from the member's role.
/// Re-running is safe: existing roles are kept and missing grants are added.
/// </summary>
public class PlatformRoleDataSeedContributor : IDataSeedContributor, ITransientDependency
{
    private readonly IIdentityRoleRepository _identityRoleRepository;
    private readonly IdentityRoleManager _identityRoleManager;
    private readonly ILookupNormalizer _lookupNormalizer;
    private readonly IPermissionDataSeeder _permissionDataSeeder;
    private readonly IGuidGenerator _guidGenerator;
    private readonly ICurrentTenant _currentTenant;

    public PlatformRoleDataSeedContributor(
        IIdentityRoleRepository identityRoleRepository,
        IdentityRoleManager identityRoleManager,
        ILookupNormalizer lookupNormalizer,
        IPermissionDataSeeder permissionDataSeeder,
        IGuidGenerator guidGenerator,
        ICurrentTenant currentTenant
    )
    {
        _identityRoleRepository = identityRoleRepository;
        _identityRoleManager = identityRoleManager;
        _lookupNormalizer = lookupNormalizer;
        _permissionDataSeeder = permissionDataSeeder;
        _guidGenerator = guidGenerator;
        _currentTenant = currentTenant;
    }

    [UnitOfWork]
    public virtual async Task SeedAsync(DataSeedContext context)
    {
        // Platform users are global (host side); organization tenants get permissions from memberships instead.
        if (context.TenantId is not null)
        {
            return;
        }

        using (_currentTenant.Change(null))
        {
            await EnsureRoleAsync(RoleConstants.CitizenRoleName, isDefault: true, SinyalioPermissions.GetCitizenPermissions());
            await EnsureRoleAsync(RoleConstants.ModeratorRoleName, isDefault: false, SinyalioPermissions.GetModeratorPermissions());
        }
    }

    private async Task EnsureRoleAsync(string roleName, bool isDefault, IReadOnlyList<string> permissions)
    {
        var normalizedName = _lookupNormalizer.NormalizeName(roleName);
        if (await _identityRoleRepository.FindByNormalizedNameAsync(normalizedName) is null)
        {
            var role = new IdentityRole(_guidGenerator.Create(), roleName)
            {
                IsDefault = isDefault,
                IsPublic = true
            };

            (await _identityRoleManager.CreateAsync(role)).CheckErrors();
        }

        await _permissionDataSeeder.SeedAsync(RolePermissionValueProvider.ProviderName, roleName, permissions);
    }
}
