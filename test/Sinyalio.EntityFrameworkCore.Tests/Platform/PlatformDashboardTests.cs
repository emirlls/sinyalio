using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Shouldly;
using Sinyalio.Dtos.Platform;
using Sinyalio.Dtos.Signals;
using Sinyalio.EntityFrameworkCore;
using Sinyalio.Enums;
using Sinyalio.Services.Platform;
using Sinyalio.Services.Signals;
using Sinyalio.Signals;
using Volo.Abp.EntityFrameworkCore;
using Volo.Abp.Identity;
using Xunit;
using IdentityUser = Volo.Abp.Identity.IdentityUser;

namespace Sinyalio.Platform;

/// <summary>
/// The platform dashboard counts the whole platform, and the tests share one database, so each test reads the
/// dashboard before and after it adds its own data and checks the difference.
/// </summary>
public class PlatformDashboardTests : SignalIntegrationTestBase
{
    /// <summary>Screening publishes clean reports, as in production.</summary>
    protected override bool ScreeningHoldsEveryReport => false;

    private const string HeldDescription = "Gece lamba yanmıyor, ulaşmak için 0532 123 45 67 numarasını arayın.";

    public PlatformDashboardTests(PostgisFixture database) : base(database)
    {
    }

    private IPlatformDashboardAppService Dashboard => GetRequiredService<IPlatformDashboardAppService>();

    private Task<PlatformDashboardDto> WeekAsync() => Dashboard.GetAsync(new PlatformDashboardInput { Period = DashboardPeriod.Week });

    private Task SubmittedDaysAgoAsync(Guid reportId, int days) => WithUnitOfWorkAsync(async () =>
    {
        var context = await GetRequiredService<IDbContextProvider<SinyalioDbContext>>().GetDbContextAsync();
        await context.Database.ExecuteSqlInterpolatedAsync(
            $"UPDATE reports SET submitted_at = submitted_at - make_interval(days => {days}) WHERE id = {reportId}");
    });

    [Fact]
    public async Task The_dashboard_counts_reports_users_and_confirmations_in_the_period()
    {
        var before = await WeekAsync();
        var data = await ArrangeAsync();
        var first = await SubmittedAsync(data);
        await SubmittedAsync(data, northMeters: 300);
        await SubmittedAsync(data, northMeters: 600, category: data.Roads);
        var old = await SubmittedAsync(data, northMeters: 900, category: data.Roads);
        await SubmittedDaysAgoAsync(old.Id, 40);
        var userId = Guid.NewGuid();
        await WithUnitOfWorkAsync(async () => (await GetRequiredService<IdentityUserManager>()
            .CreateAsync(new IdentityUser(userId, $"pano{userId:N}"[..20], $"pano{userId:N}@example.com"), "Passw0rd!x")).CheckErrors());
        var signal = await SignalOfAsync(first);
        await AsUserAsync(new Security.TestUser(userId, "pano", "Pano", "Kişi"), () =>
            GetRequiredService<ISignalParticipationAppService>().ConfirmAsync(signal.Id, new ConfirmSignalDto { Type = ConfirmationType.Experiencing }));

        var after = await WeekAsync();

        (after.Totals.Reports - before.Totals.Reports).ShouldBe(3);
        (after.Totals.NewUsers - before.Totals.NewUsers).ShouldBe(1);
        (after.Totals.Confirmations - before.Totals.Confirmations).ShouldBe(1);
        after.Activity.Count.ShouldBe(7);
        (after.Activity[^1].Reports - before.Activity[^1].Reports).ShouldBe(3);
    }

    [Fact]
    public async Task Resolved_votes_are_counted_apart_from_support()
    {
        var before = await WeekAsync();
        var data = await ArrangeAsync();
        var signal = await SignalOfAsync(await SubmittedAsync(data));
        var participation = GetRequiredService<ISignalParticipationAppService>();
        await AsUserAsync(new Security.TestUser(Guid.NewGuid(), "oy1", "Oy", "Bir"), () =>
            participation.ConfirmAsync(signal.Id, new ConfirmSignalDto { Type = ConfirmationType.Resolved }));
        await AsUserAsync(new Security.TestUser(Guid.NewGuid(), "oy2", "Oy", "İki"), () =>
            participation.ConfirmAsync(signal.Id, new ConfirmSignalDto { Type = ConfirmationType.Experiencing }));

        var after = await WeekAsync();

        (after.Community.ResolvedVotes - before.Community.ResolvedVotes).ShouldBe(1);
        (after.Totals.Confirmations - before.Totals.Confirmations).ShouldBe(2);
    }

    [Fact]
    public async Task Auto_published_share_is_the_fraction_of_decisions_made_by_screening()
    {
        var before = (await WeekAsync()).Moderation;
        var data = await ArrangeAsync();
        await SubmittedAsync(data);
        await SubmittedAsync(data, northMeters: 300);
        await SubmittedAsync(data, northMeters: 600);
        var held = await SubmittedAsync(data, northMeters: 900, description: HeldDescription);
        await ApproveAsync(held);

        var after = (await WeekAsync()).Moderation;

        (after.AutoPublished - before.AutoPublished).ShouldBe(3);
        (after.Decisions - before.Decisions).ShouldBe(4);
        after.AutoPublishedShare.ShouldBe((double)after.AutoPublished / after.Decisions, 1e-9);
    }

    [Fact]
    public async Task Median_decision_time_uses_resolved_manual_cases()
    {
        var data = await ArrangeAsync();
        var held = await SubmittedAsync(data, description: HeldDescription);
        await ApproveAsync(held);

        var moderation = (await WeekAsync()).Moderation;

        moderation.MedianDecisionMinutes.ShouldNotBeNull().ShouldBeGreaterThanOrEqualTo(0);
    }

    [Fact]
    public async Task A_month_is_counted_by_day_and_a_year_by_month()
    {
        var month = await Dashboard.GetAsync(new PlatformDashboardInput { Period = DashboardPeriod.Month });
        var year = await Dashboard.GetAsync(new PlatformDashboardInput { Period = DashboardPeriod.Year });

        month.Activity.Count.ShouldBe(30);
        year.Activity.Count.ShouldBe(12);
        year.Activity.ShouldAllBe(b => b.Date.Day == 1);
        year.Activity.Sum(b => b.Reports).ShouldBe(year.Totals.Reports);
    }
}
