using System.Linq;
using System.Threading.Tasks;
using Shouldly;
using Sinyalio.Constants;
using Sinyalio.Data;
using Volo.Abp.Data;
using Volo.Abp.Identity;
using Xunit;

namespace Sinyalio.Identity;

public class PlatformRoleDataSeedContributorTests : SinyalioIntegrationTestBase
{
    public PlatformRoleDataSeedContributorTests(PostgisFixture database) : base(database)
    {
    }

    private Task SeedAsync() => GetRequiredService<PlatformRoleDataSeedContributor>().SeedAsync(new DataSeedContext());

    [Fact]
    public async Task Seed_creates_the_default_public_citizen_role()
    {
        await SeedAsync();

        var role = await WithUnitOfWorkAsync(() => GetRequiredService<IIdentityRoleRepository>().FindByNormalizedNameAsync("CITIZEN"));

        role.ShouldNotBeNull();
        role.Name.ShouldBe(RoleConstants.CitizenRoleName);
        role.IsDefault.ShouldBeTrue();
        role.IsPublic.ShouldBeTrue();
    }

    [Fact]
    public async Task Seed_creates_a_moderator_role_that_new_users_do_not_get()
    {
        await SeedAsync();

        var role = await WithUnitOfWorkAsync(() => GetRequiredService<IIdentityRoleRepository>().FindByNormalizedNameAsync("MODERATOR"));

        role.ShouldNotBeNull();
        role.IsDefault.ShouldBeFalse();
    }

    [Fact]
    public async Task Seeding_twice_keeps_a_single_role_each()
    {
        await SeedAsync();
        await SeedAsync();

        var roles = await WithUnitOfWorkAsync(() => GetRequiredService<IIdentityRoleRepository>().GetListAsync());

        roles.Count(r => r.Name == RoleConstants.CitizenRoleName).ShouldBe(1);
        roles.Count(r => r.Name == RoleConstants.ModeratorRoleName).ShouldBe(1);
    }
}
