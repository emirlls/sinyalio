using System.Linq;
using System.Threading.Tasks;
using Shouldly;
using Sinyalio.Security;
using Sinyalio.Services.Moderation;
using Xunit;

namespace Sinyalio.Signals;

public class ModerationCandidateTests : SignalIntegrationTestBase
{
    public ModerationCandidateTests(PostgisFixture database) : base(database)
    {
    }

    private IModerationAppService ModerationService => GetRequiredService<IModerationAppService>();

    [Fact]
    public async Task Candidates_explain_why_they_are_suggested()
    {
        var data = await ArrangeAsync();
        var first = await SubmittedAsync(data);
        await ApproveAsync(first);
        var second = await SubmittedAsync(data, northMeters: 20);

        var candidates = await AsUserAsync(TestUsers.Moderator, () => ModerationService.GetSignalCandidatesAsync(second.Id));

        var best = candidates.Items.First();
        best.Id.ShouldBe((await SignalOfAsync(first)).Id);
        // Signals sit at the centre of their reports' public (~150 m grid) places, so the distance is approximate.
        best.DistanceMeters.ShouldBeLessThan(150);
        best.DaysSinceLastSeen.ShouldBe(1);
        best.TextSimilarity.ShouldBe(1);
        best.Score.ShouldBeGreaterThanOrEqualTo(0.75);
        best.IsSuggested.ShouldBeTrue();
    }

    [Fact]
    public async Task A_weak_best_match_is_not_marked_as_suggested()
    {
        var data = await ArrangeAsync();
        var first = await SubmittedAsync(data, northMeters: 150, observedDaysAgo: 12, title: "Kaldırım çökmüş");
        await ApproveAsync(first);
        var second = await SubmittedAsync(data);

        var candidates = await AsUserAsync(TestUsers.Moderator, () => ModerationService.GetSignalCandidatesAsync(second.Id));

        candidates.Items.Single().IsSuggested.ShouldBeFalse();
    }

    [Fact]
    public async Task The_report_s_current_signal_is_not_suggested()
    {
        var data = await ArrangeAsync();
        var report = await SubmittedAsync(data);
        await ApproveAsync(report);

        var candidates = await AsUserAsync(TestUsers.Moderator, () => ModerationService.GetSignalCandidatesAsync(report.Id));

        candidates.Items.ShouldBeEmpty();
    }
}
