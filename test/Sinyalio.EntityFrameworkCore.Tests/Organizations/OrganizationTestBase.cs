using System;
using System.Threading.Tasks;
using Sinyalio.Dtos.Organizations;
using Sinyalio.Enums;
using Sinyalio.Security;
using Sinyalio.Services.Organizations;
using Sinyalio.Signals;
using Microsoft.AspNetCore.Identity;
using Volo.Abp.Identity;
using Volo.Abp.MultiTenancy;
using IdentityUser = Volo.Abp.Identity.IdentityUser;

namespace Sinyalio.Organizations;

/// <summary>Organizations need real (global) users and their own tenant; signals come from the signal test base.</summary>
public abstract class OrganizationTestBase : SignalIntegrationTestBase
{
    protected static readonly TestUser PlatformAdmin = new(Guid.NewGuid(), "platformadmin", "Platform", "Admin");

    protected OrganizationTestBase(PostgisFixture database) : base(database)
    {
    }

    protected IOrganizationMemberAppService Members => GetRequiredService<IOrganizationMemberAppService>();
    protected IOrganizationAreaAppService Areas => GetRequiredService<IOrganizationAreaAppService>();
    protected IMyOrganizationAppService MyOrganizations => GetRequiredService<IMyOrganizationAppService>();

    protected sealed record Person(TestUser User, string Email);

    protected async Task<Person> ConfirmedPersonAsync()
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var user = new IdentityUser(Guid.NewGuid(), $"kurum{suffix}", $"kurum{suffix}@example.com");
        user.SetEmailConfirmed(true);
        await WithUnitOfWorkAsync(async () =>
            (await GetRequiredService<IdentityUserManager>().CreateAsync(user, "Passw0rd!x")).CheckErrors());
        return new Person(new TestUser(user.Id, user.UserName, "Kurum", "Üyesi"), user.Email);
    }

    /// <returns>The organization's tenant id.</returns>
    protected async Task<Guid> OrganizationOwnedByAsync(Person owner, string name = "Tepebaşı Belediyesi") =>
        (await AsUserAsync(PlatformAdmin, () => GetRequiredService<IPlatformOrganizationAppService>().CreateAsync(
            new CreateOrganizationDto { Name = name, Kind = OrganizationKind.Municipality, OwnerEmail = owner.Email }))).Id;

    protected async Task<T> InOrganizationAsync<T>(Guid tenantId, Person person, Func<Task<T>> action)
    {
        using (GetRequiredService<ICurrentTenant>().Change(tenantId))
        {
            return await AsUserAsync(person.User, action);
        }
    }

    protected Task InOrganizationAsync(Guid tenantId, Person person, Func<Task> action) =>
        InOrganizationAsync(tenantId, person, async () =>
        {
            await action();
            return true;
        });

    protected Task<OrganizationMemberDto> AddMemberAsync(Guid tenantId, Person owner, Person member, OrganizationRole role) =>
        InOrganizationAsync(tenantId, owner, () => Members.AddAsync(new AddOrganizationMemberDto { Email = member.Email, Role = role }));
}
