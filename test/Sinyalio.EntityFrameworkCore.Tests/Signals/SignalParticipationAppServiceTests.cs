using System;
using System.Threading.Tasks;
using Shouldly;
using Sinyalio.Dtos.Signals;
using Sinyalio.Enums;
using Sinyalio.Security;
using Sinyalio.Services.Signals;
using Volo.Abp.Validation;
using Xunit;

namespace Sinyalio.Signals;

public class SignalParticipationAppServiceTests : SignalIntegrationTestBase
{
    public SignalParticipationAppServiceTests(PostgisFixture database) : base(database)
    {
    }

    private ISignalParticipationAppService Participation => GetRequiredService<ISignalParticipationAppService>();
    private ISignalAppService PublicSignals => GetRequiredService<ISignalAppService>();

    private static TestUser NewPerson() => new(Guid.NewGuid(), "komsu", "Komşu", "Kişi");

    private async Task<Guid> PublishedSignalIdAsync()
    {
        var data = await ArrangeAsync();
        var report = await SubmittedAsync(data);
        await ApproveAsync(report);
        return (await SignalOfAsync(report)).Id;
    }

    [Fact]
    public async Task My_participation_is_empty_before_I_do_anything()
    {
        var signalId = await PublishedSignalIdAsync();

        var mine = await AsUserAsync(NewPerson(), () => Participation.GetMineAsync(signalId));

        (mine.Confirmation, mine.Following).ShouldBe(((ConfirmationType?)null, false));
    }

    [Fact]
    public async Task My_participation_says_whether_one_of_my_reports_is_in_the_signal()
    {
        var data = await ArrangeAsync();
        var owner = NewPerson();
        var report = await SubmittedAsync(data, owner.Id);
        await ApproveAsync(report);
        var signalId = (await SignalOfAsync(report)).Id;

        (await AsUserAsync(owner, () => Participation.GetMineAsync(signalId))).IsReporter.ShouldBeTrue();
        (await AsUserAsync(NewPerson(), () => Participation.GetMineAsync(signalId))).IsReporter.ShouldBeFalse();
    }

    [Fact]
    public async Task Confirming_returns_my_answer_and_updates_the_public_counts()
    {
        var signalId = await PublishedSignalIdAsync();
        var seen = DateTime.UtcNow.AddHours(-2);

        var mine = await AsUserAsync(NewPerson(), () => Participation.ConfirmAsync(signalId,
            new ConfirmSignalDto { Type = ConfirmationType.Ongoing, Comment = "Hâlâ yanmıyor", ObservedAt = seen }));

        mine.Confirmation.ShouldBe(ConfirmationType.Ongoing);
        mine.ConfirmedObservedAt!.Value.ShouldBe(seen, TimeSpan.FromMilliseconds(1));
        var signal = await PublicSignals.GetAsync(signalId);
        (signal.ContributorCount, signal.ConfirmationCount, signal.ResolvedVoteCount).ShouldBe((2, 1, 0));
    }

    [Fact]
    public async Task Removing_my_confirmation_clears_it()
    {
        var signalId = await PublishedSignalIdAsync();
        var me = NewPerson();
        await AsUserAsync(me, () => Participation.ConfirmAsync(signalId, new ConfirmSignalDto { Type = ConfirmationType.Resolved }));

        await AsUserAsync(me, () => Participation.RemoveConfirmationAsync(signalId));

        (await AsUserAsync(me, () => Participation.GetMineAsync(signalId))).Confirmation.ShouldBeNull();
        (await PublicSignals.GetAsync(signalId)).ResolvedVoteCount.ShouldBe(0);
    }

    [Fact]
    public async Task Following_shows_in_my_participation()
    {
        var signalId = await PublishedSignalIdAsync();
        var me = NewPerson();

        await AsUserAsync(me, () => Participation.FollowAsync(signalId));
        (await AsUserAsync(me, () => Participation.GetMineAsync(signalId))).Following.ShouldBeTrue();

        await AsUserAsync(me, () => Participation.UnfollowAsync(signalId));
        (await AsUserAsync(me, () => Participation.GetMineAsync(signalId))).Following.ShouldBeFalse();
    }

    [Fact]
    public async Task An_unknown_confirmation_type_is_refused()
    {
        var signalId = await PublishedSignalIdAsync();

        await Should.ThrowAsync<AbpValidationException>(() => AsUserAsync(NewPerson(), () =>
            Participation.ConfirmAsync(signalId, new ConfirmSignalDto { Type = (ConfirmationType)42 })));
    }

    [Fact]
    public async Task A_too_long_comment_is_refused()
    {
        var signalId = await PublishedSignalIdAsync();

        await Should.ThrowAsync<AbpValidationException>(() => AsUserAsync(NewPerson(), () =>
            Participation.ConfirmAsync(signalId, new ConfirmSignalDto { Type = ConfirmationType.Experiencing, Comment = new string('a', 501) })));
    }
}
