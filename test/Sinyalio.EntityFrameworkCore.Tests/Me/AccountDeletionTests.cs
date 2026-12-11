using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using Shouldly;
using Sinyalio.Constants;
using Sinyalio.Dtos.Me;
using Sinyalio.Dtos.Signals;
using Sinyalio.Entities.Moderation;
using Sinyalio.Entities.Notifications;
using Sinyalio.Entities.Profiles;
using Sinyalio.Managers.Moderation;
using Sinyalio.Entities.Signals;
using Sinyalio.Enums;
using Sinyalio.Security;
using Sinyalio.Services.Me;
using Sinyalio.Services.Signals;
using Sinyalio.Signals;
using Volo.Abp;
using Volo.Abp.Data;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Identity;
using Xunit;
using IdentityRole = Volo.Abp.Identity.IdentityRole;
using IdentityUser = Volo.Abp.Identity.IdentityUser;

namespace Sinyalio.Me;

public class AccountDeletionTests : SignalIntegrationTestBase
{
    private const string Password = "Passw0rd!x";

    public AccountDeletionTests(PostgisFixture database) : base(database)
    {
    }

    private IMyAccountAppService Account => GetRequiredService<IMyAccountAppService>();
    private ISignalParticipationAppService Participation => GetRequiredService<ISignalParticipationAppService>();

    private async Task<TestUser> RegisteredAsync(string? role = null)
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var user = new IdentityUser(Guid.NewGuid(), $"kisi{suffix}", $"kisi{suffix}@example.com");
        await WithUnitOfWorkAsync(async () =>
        {
            var users = GetRequiredService<IdentityUserManager>();
            (await users.CreateAsync(user, Password)).CheckErrors();
            if (role is not null)
            {
                var roles = GetRequiredService<IIdentityRoleRepository>();
                if (await roles.FindByNormalizedNameAsync(role.ToUpperInvariant()) is null)
                {
                    await GetRequiredService<IdentityRoleManager>().CreateAsync(new IdentityRole(Guid.NewGuid(), role));
                }

                (await users.AddToRoleAsync(user, role)).CheckErrors();
            }
        });
        return new TestUser(user.Id, user.UserName, "Kişi", "Bir");
    }

    private Task DeleteAsync(TestUser user, string password = Password) =>
        AsUserAsync(user, async () =>
        {
            await Account.DeleteAsync(new DeleteMyAccountDto { Password = password });
            return true;
        });

    [Fact]
    public async Task Deleting_an_account_redacts_reports_and_takes_them_out_of_signals()
    {
        var data = await ArrangeAsync();
        var me = await RegisteredAsync();
        var mine = await SubmittedAsync(data, me.Id, title: "Evimin önündeki lamba");
        await ApproveAsync(mine);
        var signal = await SignalOfAsync(mine);

        await DeleteAsync(me);

        (await WithUnitOfWorkAsync(() => GetRequiredService<IIdentityUserRepository>().FindAsync(me.Id))).ShouldBeNull();
        using (GetRequiredService<IDataFilter>().Disable<ISoftDelete>())
        {
            var report = await WithUnitOfWorkAsync(() => Reports.GetAsync(mine.Id));
            report.Title.ShouldNotContain("Evimin");
            report.Description.ShouldBeEmpty();
            report.Location.EqualsExact(report.PublicLocation).ShouldBeTrue();
            report.IsDeleted.ShouldBeTrue();
        }

        (await WithUnitOfWorkAsync(() => Signals.FindActiveLinkAsync(mine.Id))).ShouldBeNull();
        (await ReloadAsync(signal)).IsPublished.ShouldBeFalse();
    }

    [Fact]
    public async Task Deleting_an_account_removes_confirmations_follows_and_notifications()
    {
        var data = await ArrangeAsync();
        var other = await SubmittedAsync(data);
        await ApproveAsync(other);
        var signalId = (await SignalOfAsync(other)).Id;
        var me = await RegisteredAsync();
        await AsUserAsync(me, () => Participation.ConfirmAsync(signalId, new ConfirmSignalDto { Type = ConfirmationType.Experiencing }));
        await AsUserAsync(me, async () => { await Participation.FollowAsync(signalId); return true; });
        await WithUnitOfWorkAsync(() => GetRequiredService<IRepository<NotificationPreference, Guid>>()
            .InsertAsync(new NotificationPreference(me.Id, false)));

        await DeleteAsync(me);

        await WithUnitOfWorkAsync(async () =>
        {
            (await GetRequiredService<IRepository<SignalConfirmation, Guid>>().CountAsync(c => c.UserId == me.Id)).ShouldBe(0);
            (await GetRequiredService<IRepository<SignalFollow, Guid>>().CountAsync(f => f.UserId == me.Id)).ShouldBe(0);
            (await GetRequiredService<IRepository<NotificationPreference, Guid>>().FindAsync(me.Id)).ShouldBeNull();
            (await GetRequiredService<IRepository<Notification, Guid>>().CountAsync(n => n.UserId == me.Id)).ShouldBe(0);
        });
        (await Signals.GetConfirmationFactsAsync(signalId)).ShouldBeEmpty();
    }

    [Fact]
    public async Task Deleting_an_account_removes_the_profile_flags_and_moderation_standing()
    {
        var data = await ArrangeAsync();
        var other = await SubmittedAsync(data);
        await ApproveAsync(other);
        var me = await RegisteredAsync();
        await AsUserAsync(me, () => GetRequiredService<IMyProfileAppService>().UpdateAsync(new UpdateMyProfileDto { CityId = data.City.City.Id }));
        await WithUnitOfWorkAsync(() => GetRequiredService<ReportFlagManager>().FlagAsync(other.Id, me.Id, FlagReason.Abusive, null));
        await WithUnitOfWorkAsync(() => GetRequiredService<IRepository<ModerationStanding, Guid>>().InsertAsync(new ModerationStanding(me.Id)));

        await DeleteAsync(me);

        await WithUnitOfWorkAsync(async () =>
        {
            (await GetRequiredService<IRepository<UserProfile, Guid>>().FindAsync(me.Id)).ShouldBeNull();
            (await GetRequiredService<IRepository<ReportFlag, Guid>>().CountAsync(f => f.UserId == me.Id)).ShouldBe(0);
            (await GetRequiredService<IRepository<ModerationStanding, Guid>>().FindAsync(me.Id)).ShouldBeNull();
        });
    }

    [Fact]
    public async Task A_wrong_password_deletes_nothing()
    {
        var me = await RegisteredAsync();

        var error = await Should.ThrowAsync<BusinessException>(() => DeleteAsync(me, "Yanlis1!parola"));

        error.Code.ShouldBe(ExceptionCodes.Account.WrongPassword);
        (await WithUnitOfWorkAsync(() => GetRequiredService<IIdentityUserRepository>().FindAsync(me.Id))).ShouldNotBeNull();
    }

    [Fact]
    public async Task Staff_cannot_delete_their_own_account()
    {
        var moderator = await RegisteredAsync(RoleConstants.ModeratorRoleName);

        var error = await Should.ThrowAsync<BusinessException>(() => DeleteAsync(moderator));

        error.Code.ShouldBe(ExceptionCodes.Account.StaffCannotDeleteThemselves);
    }

    [Fact]
    public async Task The_export_holds_the_person_s_reports_and_participation()
    {
        var data = await ArrangeAsync();
        var me = await RegisteredAsync();
        var mine = await SubmittedAsync(data, me.Id, title: "Evimin önündeki lamba");
        await ApproveAsync(mine);
        var signalId = (await SignalOfAsync(mine)).Id;

        var export = await AsUserAsync(me, () => Account.GetDataExportAsync());

        export.Profile.UserName.ShouldBe(me.UserName);
        export.Reports.Single().Title.ShouldBe("Evimin önündeki lamba");
        export.FollowedSignals.Single().SignalId.ShouldBe(signalId);
        export.Confirmations.ShouldBeEmpty();
    }
}
