using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using Shouldly;
using Sinyalio.Constants;
using Sinyalio.Dtos.Platform;
using Sinyalio.Enums;
using Sinyalio.Services.Platform;
using Sinyalio.Signals;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Identity;
using Xunit;
using IdentityRole = Volo.Abp.Identity.IdentityRole;
using IdentityUser = Volo.Abp.Identity.IdentityUser;

namespace Sinyalio.Platform;

/// <summary>Administrators see every user and everything they reported. The tests share one database, so each
/// looks up its own user by a unique name.</summary>
public class PlatformUserTests : SignalIntegrationTestBase
{
    public PlatformUserTests(PostgisFixture database) : base(database)
    {
    }

    private IPlatformUserAppService Users => GetRequiredService<IPlatformUserAppService>();

    private async Task<IdentityUser> NewUserAsync()
    {
        var id = Guid.NewGuid();
        var user = new IdentityUser(id, $"kisi{id:N}"[..20], $"kisi{id:N}@example.com");
        user.Name = "Emir";
        user.Surname = "Leylek";
        await WithUnitOfWorkAsync(async () =>
        {
            var users = GetRequiredService<IdentityUserManager>();
            var roles = GetRequiredService<IdentityRoleManager>();
            (await users.CreateAsync(user, "Passw0rd!x")).CheckErrors();
            if (await roles.FindByNameAsync(RoleConstants.ModeratorRoleName) is null)
            {
                (await roles.CreateAsync(new IdentityRole(Guid.NewGuid(), RoleConstants.ModeratorRoleName))).CheckErrors();
            }

            (await users.AddToRoleAsync(await users.GetByIdAsync(id), RoleConstants.ModeratorRoleName)).CheckErrors();
        });
        return user;
    }

    [Fact]
    public async Task Users_are_listed_with_their_roles_and_report_count()
    {
        var data = await ArrangeAsync();
        var user = await NewUserAsync();
        await SubmittedAsync(data, user.Id);
        await SubmittedAsync(data, user.Id, northMeters: 400);

        var page = await Users.GetListAsync(new PlatformUserListInput { Filter = user.UserName, MaxResultCount = 10 });

        page.TotalCount.ShouldBe(1);
        var listed = page.Items.Single();
        (listed.Id, listed.UserName, listed.Name, listed.Surname, listed.Email).ShouldBe((user.Id, user.UserName, "Emir", "Leylek", user.Email));
        listed.Roles.ShouldBe([RoleConstants.ModeratorRoleName]);
        listed.ReportCount.ShouldBe(2);
        (await Users.GetAsync(user.Id)).ReportCount.ShouldBe(2);
    }

    [Fact]
    public async Task A_users_reports_are_listed_newest_first_with_the_signal_they_joined()
    {
        var data = await ArrangeAsync();
        var user = await NewUserAsync();
        var published = await SubmittedAsync(data, user.Id);
        await ApproveAsync(published);
        var held = await SubmittedAsync(data, user.Id, northMeters: 800);

        var reports = await Users.GetReportsAsync(user.Id, new PagedResultRequestDto { MaxResultCount = 10 });

        reports.TotalCount.ShouldBe(2);
        reports.Items.Select(r => r.Id).ShouldBe([held.Id, published.Id]);
        reports.Items[1].SignalId.ShouldBe((await SignalOfAsync(published)).Id);
        reports.Items[1].ModerationStatus.ShouldBe(ModerationStatus.Approved);
        reports.Items[0].SignalId.ShouldBeNull();
        reports.Items[0].AreaPath.ShouldNotBeNullOrEmpty();
    }

    [Fact]
    public async Task An_unknown_user_is_not_found()
    {
        await Should.ThrowAsync<EntityNotFoundException>(() => Users.GetAsync(Guid.NewGuid()));
        await Should.ThrowAsync<EntityNotFoundException>(() => Users.GetReportsAsync(Guid.NewGuid(), new PagedResultRequestDto()));
    }
}
