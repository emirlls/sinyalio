using System;
using System.Linq;
using System.Threading.Tasks;
using Shouldly;
using Sinyalio.Constants;
using Sinyalio.Entities.Signals;
using Sinyalio.Enums;
using Sinyalio.Managers.Signals;
using Volo.Abp;
using Volo.Abp.Domain.Repositories;
using Xunit;

namespace Sinyalio.Signals;

public class SignalParticipationManagerTests : SignalIntegrationTestBase
{
    public SignalParticipationManagerTests(PostgisFixture database) : base(database)
    {
    }

    private SignalParticipationManager Participation => GetRequiredService<SignalParticipationManager>();

    private async Task<(Arranged Data, Guid Owner, Signal Signal)> PublishedSignalAsync()
    {
        var data = await ArrangeAsync();
        var owner = Guid.NewGuid();
        var report = await SubmittedAsync(data, owner);
        await ApproveAsync(report);
        return (data, owner, await SignalOfAsync(report));
    }

    private Task ConfirmAsync(Signal signal, Guid userId, ConfirmationType type, DateTime? observedAt = null) =>
        WithUnitOfWorkAsync(async () =>
            await Participation.ConfirmAsync(await Signals.GetAsync(signal.Id), userId, type, null, observedAt));

    private Task<int> CountAsync<T>(Guid signalId) where T : class, Volo.Abp.Domain.Entities.IEntity<Guid> =>
        WithUnitOfWorkAsync(async () => (await GetRequiredService<IRepository<T, Guid>>().GetListAsync())
            .Count(e => (Guid)e.GetType().GetProperty("SignalId")!.GetValue(e)! == signalId));

    [Fact]
    public async Task Confirming_again_replaces_the_earlier_answer_and_counts_the_person_once()
    {
        var (_, _, signal) = await PublishedSignalAsync();
        var person = Guid.NewGuid();

        await ConfirmAsync(signal, person, ConfirmationType.Experiencing);
        var supported = await ReloadAsync(signal);
        (supported.ContributorCount, supported.ConfirmationCount, supported.ResolvedVoteCount).ShouldBe((2, 1, 0));

        await ConfirmAsync(signal, person, ConfirmationType.Resolved);
        var resolved = await ReloadAsync(signal);
        (resolved.ContributorCount, resolved.ConfirmationCount, resolved.ResolvedVoteCount).ShouldBe((1, 0, 1));
        (await CountAsync<SignalConfirmation>(signal.Id)).ShouldBe(1);
    }

    [Theory]
    [InlineData(ConfirmationType.Experiencing)]
    [InlineData(ConfirmationType.Ongoing)]
    [InlineData(ConfirmationType.NotExperienced)]
    public async Task A_report_owner_may_not_vouch_for_their_own_signal(ConfirmationType type)
    {
        var (_, owner, signal) = await PublishedSignalAsync();

        var error = await Should.ThrowAsync<BusinessException>(() => ConfirmAsync(signal, owner, type));

        error.Code.ShouldBe(ExceptionCodes.Signal.OwnReportOnlyResolved);
        (await CountAsync<SignalConfirmation>(signal.Id)).ShouldBe(0);
    }

    [Fact]
    public async Task A_report_owner_may_say_the_problem_is_resolved()
    {
        var (_, owner, signal) = await PublishedSignalAsync();

        await ConfirmAsync(signal, owner, ConfirmationType.Resolved);

        var resolved = await ReloadAsync(signal);
        (resolved.ContributorCount, resolved.ResolvedVoteCount).ShouldBe((0, 1));
    }

    [Fact]
    public async Task Confirmations_from_others_make_a_signal_active()
    {
        var (_, _, signal) = await PublishedSignalAsync();

        await ConfirmAsync(signal, Guid.NewGuid(), ConfirmationType.Experiencing);
        await ConfirmAsync(signal, Guid.NewGuid(), ConfirmationType.Ongoing);

        var active = await ReloadAsync(signal);
        (active.ReportCount, active.ContributorCount, active.Status).ShouldBe((1, 3, SignalStatus.Active));
    }

    [Fact]
    public async Task Three_resolved_votes_resolve_a_signal()
    {
        var (_, _, signal) = await PublishedSignalAsync();

        for (var i = 0; i < 3; i++)
        {
            await ConfirmAsync(signal, Guid.NewGuid(), ConfirmationType.Resolved);
        }

        (await ReloadAsync(signal)).Status.ShouldBe(SignalStatus.Resolved);
    }

    [Fact]
    public async Task A_later_supporting_observation_moves_the_last_seen_time()
    {
        var (_, _, signal) = await PublishedSignalAsync();
        var seen = DateTime.UtcNow.AddMinutes(-5);

        await ConfirmAsync(signal, Guid.NewGuid(), ConfirmationType.Ongoing, seen);

        (await ReloadAsync(signal)).LastObservedAt.ShouldBe(seen, TimeSpan.FromMilliseconds(1));
    }

    [Fact]
    public async Task Removing_a_confirmation_recounts()
    {
        var (_, _, signal) = await PublishedSignalAsync();
        var person = Guid.NewGuid();
        await ConfirmAsync(signal, person, ConfirmationType.Experiencing);

        await WithUnitOfWorkAsync(async () => await Participation.RemoveConfirmationAsync(await Signals.GetAsync(signal.Id), person));

        var recounted = await ReloadAsync(signal);
        (recounted.ContributorCount, recounted.ConfirmationCount).ShouldBe((1, 0));
        (await CountAsync<SignalConfirmation>(signal.Id)).ShouldBe(0);
    }

    [Fact]
    public async Task Confirming_an_unpublished_signal_is_refused()
    {
        var (data, owner, signal) = await PublishedSignalAsync();
        await WithUnitOfWorkAsync(async () =>
        {
            var link = await Signals.FindActiveLinkAsync((await Reports.GetListAsync()).Single(r => r.OwnerId == owner).Id);
            await Moderation.UnpublishAsync(await Reports.GetAsync(link!.ReportId), Moderator, ModerationReason.Spam, null);
        });

        var error = await Should.ThrowAsync<BusinessException>(() => ConfirmAsync(signal, Guid.NewGuid(), ConfirmationType.Experiencing));
        error.Code.ShouldBe(ExceptionCodes.Signal.NotPublished);
        var follow = await Should.ThrowAsync<BusinessException>(() => WithUnitOfWorkAsync(async () =>
            await Participation.FollowAsync(await Signals.GetAsync(signal.Id), Guid.NewGuid())));
        follow.Code.ShouldBe(ExceptionCodes.Signal.NotPublished);
    }

    [Fact]
    public async Task A_confirmation_in_the_future_is_refused()
    {
        var (_, _, signal) = await PublishedSignalAsync();

        var error = await Should.ThrowAsync<BusinessException>(() =>
            ConfirmAsync(signal, Guid.NewGuid(), ConfirmationType.Experiencing, DateTime.UtcNow.AddHours(2)));

        error.Code.ShouldBe(ExceptionCodes.Signal.ObservedInFuture);
    }

    [Fact]
    public async Task Following_twice_keeps_one_follow_and_unfollowing_twice_is_fine()
    {
        var (_, _, signal) = await PublishedSignalAsync();
        var person = Guid.NewGuid();

        for (var i = 0; i < 2; i++)
        {
            await WithUnitOfWorkAsync(async () => await Participation.FollowAsync(await Signals.GetAsync(signal.Id), person));
        }

        (await WithUnitOfWorkAsync(() => Signals.GetFollowerIdsAsync(signal.Id))).Count(id => id == person).ShouldBe(1);
        for (var i = 0; i < 2; i++)
        {
            await WithUnitOfWorkAsync(async () => await Participation.UnfollowAsync(await Signals.GetAsync(signal.Id), person));
        }

        (await WithUnitOfWorkAsync(() => Signals.GetFollowerIdsAsync(signal.Id))).ShouldNotContain(person);
    }

    [Fact]
    public async Task The_owner_of_an_approved_report_follows_its_signal()
    {
        var (_, owner, signal) = await PublishedSignalAsync();

        (await WithUnitOfWorkAsync(() => Signals.GetFollowerIdsAsync(signal.Id))).ShouldBe([owner]);
    }
}
