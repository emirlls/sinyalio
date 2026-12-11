using System;
using System.Linq;
using System.Threading.Tasks;
using Shouldly;
using Sinyalio.Dtos.Signals;
using Sinyalio.Enums;
using Sinyalio.Managers.Reports;
using Sinyalio.Security;
using Sinyalio.Services.Me;
using Sinyalio.Services.Signals;
using Sinyalio.Signals;
using Volo.Abp.Application.Dtos;
using Xunit;

namespace Sinyalio.Me;

public class MyActivityTests : SignalIntegrationTestBase
{
    public MyActivityTests(PostgisFixture database) : base(database)
    {
    }

    private IMyActivityAppService Activity => GetRequiredService<IMyActivityAppService>();
    private ISignalParticipationAppService Participation => GetRequiredService<ISignalParticipationAppService>();

    private static TestUser Person(Guid id) => new(id, "kisi" + id.ToString("N")[..6], "Kişi", "Bir");

    [Fact]
    public async Task The_overview_counts_the_person_s_own_reports_and_participation()
    {
        var data = await ArrangeAsync();
        var me = Guid.NewGuid();
        await WithUnitOfWorkAsync(() => ReportManager.CreateDraftAsync(me, new ReportDraftInput("Sokak lambası yanmıyor",
            "Akşamları karanlık.", data.Lighting.Id, null, DateTime.UtcNow.AddHours(-1), 
            data.City.Latitude, data.City.Longitude)));
        await SubmittedAsync(data, me);
        var published = await SubmittedAsync(data, me);
        await ApproveAsync(published);
        var other = await SubmittedAsync(data, northMeters: 2000);
        await ApproveAsync(other);
        var otherSignal = (await SignalOfAsync(other)).Id;
        await AsUserAsync(Person(me), () => Participation.ConfirmAsync(otherSignal, new ConfirmSignalDto { Type = ConfirmationType.Experiencing }));

        var overview = await AsUserAsync(Person(me), () => Activity.GetOverviewAsync());

        (overview.DraftCount, overview.InReviewCount, overview.PublishedCount).ShouldBe((1, 1, 1));
        overview.FollowingCount.ShouldBe(1);
        overview.ConfirmationCount.ShouldBe(1);
    }

    [Fact]
    public async Task Followed_signals_list_only_published_ones()
    {
        var data = await ArrangeAsync();
        var me = Guid.NewGuid();
        var kept = await SubmittedAsync(data, me);
        await ApproveAsync(kept);
        var hidden = await SubmittedAsync(data, me, northMeters: 3000);
        await ApproveAsync(hidden);
        await WithUnitOfWorkAsync(async () => await Moderation.UnpublishAsync(await Reports.GetAsync(hidden.Id), Moderator,
            ModerationReason.Spam, null));

        var followed = await AsUserAsync(Person(me), () => Activity.GetFollowedSignalsAsync(new PagedResultRequestDto()));

        followed.TotalCount.ShouldBe(1);
        followed.Items.Single().Id.ShouldBe((await SignalOfAsync(kept)).Id);
    }

    [Fact]
    public async Task Confirmed_signals_list_the_ones_the_person_answered()
    {
        var data = await ArrangeAsync();
        var me = Guid.NewGuid();
        var answered = await SubmittedAsync(data);
        await ApproveAsync(answered);
        var other = await SubmittedAsync(data, northMeters: 2000);
        await ApproveAsync(other);
        var answeredSignal = (await SignalOfAsync(answered)).Id;
        await AsUserAsync(Person(me), () => Participation.ConfirmAsync(answeredSignal, new ConfirmSignalDto { Type = ConfirmationType.Experiencing }));

        var confirmed = await AsUserAsync(Person(me), () => Activity.GetConfirmedSignalsAsync(new PagedResultRequestDto()));

        confirmed.TotalCount.ShouldBe(1);
        confirmed.Items.Single().Id.ShouldBe(answeredSignal);
    }
}
