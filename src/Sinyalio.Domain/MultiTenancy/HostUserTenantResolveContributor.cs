using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Users;

namespace Sinyalio.MultiTenancy;

/// <summary>
/// Takes the place of ABP's <see cref="CurrentUserTenantResolveContributor"/>, which keeps every signed-in user in the
/// tenant of their account. Accounts here are global (host) and a request picks its company with the <c>__tenant</c>
/// header, so for them the choice is left to the request contributors. The choice only selects the context: company
/// endpoints still require an active membership of that company. A user of a tenant stays in it, as before.
/// </summary>
public class HostUserTenantResolveContributor : TenantResolveContributorBase
{
    public const string ContributorName = "HostUser";

    public override string Name => ContributorName;

    public override Task ResolveAsync(ITenantResolveContext context)
    {
        var currentUser = context.ServiceProvider.GetRequiredService<ICurrentUser>();
        if (currentUser is { IsAuthenticated: true, TenantId: not null })
        {
            context.Handled = true;
            context.TenantIdOrName = currentUser.TenantId.Value.ToString();
        }

        return Task.CompletedTask;
    }
}
