using Sinyalio.Controllers.Me;
using Sinyalio.Controllers.Platform;
using Sinyalio.Permissions.Platform;
using Sinyalio.Services.Platform;
using Sinyalio.Services.Me;
using Sinyalio.Permissions.Privacy;
using Sinyalio.Permissions.Categories;
using Sinyalio.Permissions.Signals;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Localization;
using Shouldly;
using Sinyalio.Controllers.Areas;
using Sinyalio.Controllers.Categories;
using Sinyalio.Services.Areas;
using Sinyalio.Services.Signals;
using Sinyalio.Controllers.Signals;
using Sinyalio.Services.Categories;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Localization;
using Xunit;

namespace Sinyalio.Permissions;

public class PermissionTests : SinyalioApplicationTestBase
{
    /// <summary>Endpoints that are public on purpose: every method of these, and only these, is anonymous.</summary>
    private static readonly HashSet<Type> PublicEndpointTypes = [
        typeof(CategoryAppService), typeof(CategoryController),
        typeof(AreaAppService), typeof(AreaController),
        typeof(SignalAppService), typeof(SignalController)
    ];

    private static IReadOnlyList<Type> GetEndpointTypes()
    {
        return typeof(SinyalioAppService).Assembly.GetTypes()
            .Where(t => t.IsSubclassOf(typeof(SinyalioAppService)))
            .Concat(typeof(SinyalioController).Assembly.GetTypes().Where(t => t.IsSubclassOf(typeof(SinyalioController))))
            .Where(t => !t.IsAbstract)
            .OrderBy(t => t.FullName)
            .ToList();
    }

    // A fact over every endpoint rather than a theory per endpoint: it also holds while no endpoint exists yet.
    [Fact]
    public void Every_endpoint_requires_a_defined_permission()
    {
        var definedPermissions = SinyalioPermissions.GetAll().ToHashSet();

        foreach (var endpointType in GetEndpointTypes().Where(t => !PublicEndpointTypes.Contains(t)))
        {
            var typePolicies = endpointType.GetCustomAttributes<AuthorizeAttribute>().Select(a => a.Policy).ToList();
            var endpoints = endpointType
                .GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                .Where(m => !m.IsSpecialName)
                .ToList();

            endpoints.ShouldNotBeEmpty();
            foreach (var endpoint in endpoints)
            {
                endpoint.GetCustomAttribute<AllowAnonymousAttribute>().ShouldBeNull($"{endpointType.Name}.{endpoint.Name} is anonymous.");
                var policies = endpoint.GetCustomAttributes<AuthorizeAttribute>().Select(a => a.Policy).Concat(typePolicies).ToList();

                policies.ShouldNotBeEmpty($"{endpointType.Name}.{endpoint.Name} has no permission.");
                policies.Where(policy => policy is not null).ShouldAllBe(policy => definedPermissions.Contains(policy!),
                    $"{endpointType.Name}.{endpoint.Name} uses an undefined permission.");
            }
        }
    }

    [Theory]
    [InlineData(nameof(SignalParticipationController.ConfirmAsync))]
    [InlineData(nameof(SignalParticipationController.RemoveConfirmationAsync))]
    public void Confirming_a_signal_needs_the_participate_permission(string endpoint)
    {
        foreach (var type in new[] { typeof(SignalParticipationAppService), typeof(SignalParticipationController) })
        {
            type.GetMethod(endpoint)!.GetCustomAttributes<AuthorizeAttribute>().Select(a => a.Policy)
                .ShouldContain(SignalPermissions.Participate, $"{type.Name}.{endpoint}");
        }
    }

    [Fact]
    public void Updating_matching_needs_the_category_manage_permission()
    {
        foreach (var type in new[] { typeof(CategoryMatchingAppService), typeof(CategoryMatchingController) })
        {
            type.GetMethod(nameof(CategoryMatchingAppService.UpdateAsync))!.GetCustomAttributes<AuthorizeAttribute>()
                .Select(a => a.Policy).ShouldContain(CategoryPermissions.Manage, type.Name);
        }
    }

    [Fact]
    public void Deleting_an_account_needs_the_privacy_delete_permission()
    {
        foreach (var type in new[] { typeof(MyAccountAppService), typeof(MyAccountController) })
        {
            type.GetMethod(nameof(MyAccountAppService.DeleteAsync))!.GetCustomAttributes<AuthorizeAttribute>()
                .Select(a => a.Policy).ShouldContain(PrivacyPermissions.Delete, type.Name);
        }

        SinyalioPermissions.GetModeratorPermissions().ShouldNotContain(PrivacyPermissions.Delete);
    }

    [Fact]
    public void Only_administrators_may_see_users_and_their_reports()
    {
        foreach (var type in new[] { typeof(PlatformUserAppService), typeof(PlatformUserController) })
        {
            type.GetCustomAttributes<AuthorizeAttribute>().Select(a => a.Policy).ShouldContain(PlatformPermissions.Users, type.Name);
        }

        SinyalioPermissions.GetAll().ShouldContain(PlatformPermissions.Users);
        SinyalioPermissions.GetCitizenPermissions().ShouldNotContain(PlatformPermissions.Users);
        SinyalioPermissions.GetModeratorPermissions().ShouldNotContain(PlatformPermissions.Users);
    }

    [Fact]
    public void Moderators_may_tune_matching()
    {
        SinyalioPermissions.GetModeratorPermissions().ShouldContain(CategoryPermissions.Default);
        SinyalioPermissions.GetModeratorPermissions().ShouldContain(CategoryPermissions.Manage);
    }

    [Fact]
    public void Citizens_may_follow_and_confirm_signals()
    {
        SinyalioPermissions.GetCitizenPermissions().ShouldContain(SignalPermissions.Default);
        SinyalioPermissions.GetCitizenPermissions().ShouldContain(SignalPermissions.Participate);
    }

    [Fact]
    public void Public_endpoints_are_anonymous_throughout()
    {
        foreach (var endpointType in PublicEndpointTypes)
        {
            var isAnonymousType = endpointType.GetCustomAttribute<AllowAnonymousAttribute>() is not null;
            endpointType
                .GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                .Where(m => !m.IsSpecialName)
                .ShouldAllBe(m => isAnonymousType || m.GetCustomAttribute<AllowAnonymousAttribute>() != null);
        }
    }

    [Fact]
    public async Task Every_permission_is_defined_and_localized_in_both_languages()
    {
        var definitionManager = GetRequiredService<IPermissionDefinitionManager>();
        var localizerFactory = GetRequiredService<IStringLocalizerFactory>();

        var defined = (await definitionManager.GetPermissionsAsync())
            .Where(p => p.Name.StartsWith(SinyalioPermissions.Prefix + "."))
            .ToList();

        defined.Select(p => p.Name).ShouldBe(SinyalioPermissions.GetAll(), ignoreOrder: true);

        foreach (var culture in new[] { "en", "tr" })
        {
            using (CultureHelper.Use(culture))
            {
                foreach (var permission in defined)
                {
                    permission.DisplayName.Localize(localizerFactory).ResourceNotFound
                        .ShouldBeFalse($"{permission.Name} has no '{culture}' text.");
                }
            }
        }
    }
}
