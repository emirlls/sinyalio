using Shouldly;
using Sinyalio.Managers.Signals;
using Sinyalio.Managers.Signals.Matching;
using Xunit;

namespace Sinyalio.Signals.Matching;

public class MatchScorerTests
{
    private static readonly SignalOptions Options = new();

    [Fact]
    public void A_signal_on_the_spot_seen_today_with_the_same_title_scores_one() =>
        MatchScorer.Score(0, 300, 0, 14, 1, Options).ShouldBe(1, 1e-9);

    [Fact]
    public void Distance_counts_most() =>
        MatchScorer.Score(0, 300, 7, 14, 0, Options).ShouldBeGreaterThan(MatchScorer.Score(250, 300, 0, 14, 0.3, Options));

    [Fact]
    public void Out_of_range_inputs_are_clamped() =>
        MatchScorer.Score(600, 300, 30, 14, 1.5, Options).ShouldBe(0.3, 1e-9);
}
