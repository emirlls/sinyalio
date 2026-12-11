using System;
using System.Linq;
using System.Threading.Tasks;
using Shouldly;
using Sinyalio.Dtos.Moderation;
using Sinyalio.Enums;
using Sinyalio.Managers.Moderation;
using Sinyalio.Security;
using Sinyalio.Services.Moderation;
using Sinyalio.Signals;
using Xunit;

namespace Sinyalio.Moderation;

/// <summary>The queue's three views: what needs a moderator, what screening published, and what was decided.</summary>
public class ModerationQueueViewTests : SignalIntegrationTestBase
{
    protected override bool ScreeningHoldsEveryReport => false;

    public ModerationQueueViewTests(PostgisFixture database) : base(database)
    {
    }

    private IModerationAppService Queue => GetRequiredService<IModerationAppService>();

    /// <summary>The view, kept to this test's own city (other tests share the database).</summary>
    private Task<ModerationQueueItemDto[]> ViewAsync(ModerationQueueView view, Arranged data) =>
        AsUserAsync(TestUsers.Moderator, async () => (await Queue.GetQueueAsync(new ModerationQueueInput
        {
            View = view, CityId = data.City.City.Id, CategoryId = data.Roads.Id, MaxResultCount = 100
        })).Items.ToArray());

    [Fact]
    public async Task Needs_review_lists_held_and_flagged_reports_first_by_priority()
    {
        var data = await ArrangeAsync();
        var flagged = await SubmittedAsync(data, category: data.Roads, title: "Yolda çukur var");
        await WithUnitOfWorkAsync(() => GetRequiredService<ReportFlagManager>().FlagAsync(flagged.Id, Guid.NewGuid(), FlagReason.Misleading, null));
        var held = await SubmittedAsync(data, category: data.Roads, title: "Yolda çukur var", description: "Arayın 0532 123 45 67");

        var items = await ViewAsync(ModerationQueueView.NeedsReview, data);

        items.Select(i => i.Id).ShouldBe([held.Id, flagged.Id]);
        (items[0].Reasons, items[1].Reasons, items[1].FlagCount)
            .ShouldBe((ScreeningFlag.PersonalData, ScreeningFlag.Flagged, 1));
    }

    [Fact]
    public async Task Recently_published_lists_auto_published_reports_of_the_last_week()
    {
        var data = await ArrangeAsync();
        var first = await SubmittedAsync(data, category: data.Roads, title: "Kaldırım kırık");
        var second = await SubmittedAsync(data, category: data.Roads, title: "Kaldırım kırık", northMeters: 1000);
        await SubmittedAsync(data, category: data.Roads, description: "Arayın 0532 123 45 67");

        var items = await ViewAsync(ModerationQueueView.RecentlyPublished, data);

        items.Select(i => i.Id).ShouldBe([second.Id, first.Id]);
        items.ShouldAllBe(i => i.Decision == ModerationDecision.AutoPublished && i.ResolvedAt != null);
    }

    [Fact]
    public async Task Decided_lists_resolved_cases_newest_first()
    {
        var data = await ArrangeAsync();
        var rejected = await SubmittedAsync(data, category: data.Roads, description: "Arayın 0532 123 45 67");
        var published = await SubmittedAsync(data, category: data.Roads, description: "Mail: ali@ornek.com");
        await AsUserAsync(TestUsers.Moderator, () => Queue.RejectAsync(rejected.Id, new ModerationDecisionDto { Reason = ModerationReason.PersonalData }));
        await AsUserAsync(TestUsers.Moderator, () => Queue.ApproveAsync(published.Id, new ApproveReportDto()));

        var items = await ViewAsync(ModerationQueueView.Decided, data);

        items.Select(i => (i.Id, i.Decision)).ShouldBe([
            (published.Id, (ModerationDecision?)ModerationDecision.Approved),
            (rejected.Id, (ModerationDecision?)ModerationDecision.Rejected)
        ]);
    }
}
