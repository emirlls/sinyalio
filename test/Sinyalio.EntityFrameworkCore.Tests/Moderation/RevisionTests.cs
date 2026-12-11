using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Shouldly;
using Sinyalio.Constants;
using Sinyalio.Entities.Notifications;
using Sinyalio.Entities.Reports;
using Sinyalio.Entities.Signals;
using Sinyalio.Enums;
using Sinyalio.Managers.Moderation;
using Sinyalio.Repositories.Moderation;
using Sinyalio.Signals;
using Volo.Abp;
using Volo.Abp.Domain.Repositories;
using Xunit;

namespace Sinyalio.Moderation;

/// <summary>A moderator can change any decision; repeated removals put a person on probation.</summary>
public class RevisionTests : SignalIntegrationTestBase
{
    protected override bool ScreeningHoldsEveryReport => false;

    public RevisionTests(PostgisFixture database) : base(database)
    {
    }

    private Task ReviseAsync(Guid reportId, ModerationRevision revision, Guid? moderator = null) =>
        WithUnitOfWorkAsync(async () => await Moderation.ReviseAsync(await Reports.GetAsync(reportId), moderator ?? Moderator, revision));

    private Task RemoveAsync(Guid reportId, ModerationReason reason = ModerationReason.Spam) =>
        ReviseAsync(reportId, new ModerationRevision(false, reason));

    private Task<Report> ReloadAsync(Report report) => WithUnitOfWorkAsync(() => Reports.GetAsync(report.Id));

    private Task<List<NotificationType>> NotificationsOfAsync(Guid userId) => WithUnitOfWorkAsync(async () =>
        (await GetRequiredService<IRepository<Notification, Guid>>().GetListAsync(n => n.UserId == userId))
        .OrderBy(n => n.CreationTime).Select(n => n.Type).ToList());

    private Task<SignalReport?> ActiveLinkAsync(Report report) => WithUnitOfWorkAsync(() => Signals.FindActiveLinkAsync(report.Id));

    private async Task<ScreeningFlag?> HeldForAsync(Report report)
    {
        var open = await WithUnitOfWorkAsync(() => GetRequiredService<IModerationCaseRepository>().FindOpenByReportAsync(report.Id));
        return open?.Reasons;
    }

    [Fact]
    public async Task A_rejected_report_can_be_published_later()
    {
        var data = await ArrangeAsync();
        var owner = Guid.NewGuid();
        var report = await SubmittedAsync(data, owner, description: "Arayın: 0532 123 45 67");
        await WithUnitOfWorkAsync(async () => await Moderation.RejectAsync(await Reports.GetAsync(report.Id), Moderator, ModerationReason.Spam, null));

        await ReviseAsync(report.Id, new ModerationRevision(true));

        (await ReloadAsync(report)).ModerationStatus.ShouldBe(ModerationStatus.Approved);
        (await ActiveLinkAsync(report)).ShouldNotBeNull();
        (await NotificationsOfAsync(owner)).ShouldBe([NotificationType.ReportRejected, NotificationType.ReportApproved]);
    }

    [Fact]
    public async Task An_auto_published_report_can_be_rejected()
    {
        var data = await ArrangeAsync();
        var owner = Guid.NewGuid();
        var report = await SubmittedAsync(data, owner);

        await RemoveAsync(report.Id);

        var stored = await ReloadAsync(report);
        (stored.ModerationStatus, stored.ModerationReason).ShouldBe((ModerationStatus.Rejected, (ModerationReason?)ModerationReason.Spam));
        (await ActiveLinkAsync(report)).ShouldBeNull();
        (await NotificationsOfAsync(owner)).Last().ShouldBe(NotificationType.ReportUnpublished);
    }

    [Fact]
    public async Task Publishing_rejecting_and_publishing_again_keeps_one_signal_link()
    {
        var data = await ArrangeAsync();
        var report = await SubmittedAsync(data);
        await RemoveAsync(report.Id);
        var signalsBefore = await WithUnitOfWorkAsync(() => Signals.GetCountAsync());

        await ReviseAsync(report.Id, new ModerationRevision(true));

        var links = await WithUnitOfWorkAsync(() =>
            GetRequiredService<IRepository<SignalReport, Guid>>().GetListAsync(l => l.ReportId == report.Id && l.IsActive));
        links.ShouldHaveSingleItem();
        (await WithUnitOfWorkAsync(() => Signals.GetCountAsync())).ShouldBeLessThanOrEqualTo(signalsBefore + 1);
    }

    [Fact]
    public async Task Three_removals_put_a_person_on_probation()
    {
        var data = await ArrangeAsync();
        var owner = Guid.NewGuid();
        for (var i = 0; i < 3; i++)
        {
            await RemoveAsync((await SubmittedAsync(data, owner, northMeters: i * 10)).Id);
        }

        var next = await SubmittedAsync(data, owner);

        (await HeldForAsync(next)).ShouldBe(ScreeningFlag.Probation);
    }

    [Fact]
    public async Task Duplicate_removals_do_not_count_toward_probation()
    {
        var data = await ArrangeAsync();
        var owner = Guid.NewGuid();
        for (var i = 0; i < 3; i++)
        {
            await RemoveAsync((await SubmittedAsync(data, owner, northMeters: i * 10)).Id, ModerationReason.Duplicate);
        }

        var next = await SubmittedAsync(data, owner);

        (await ReloadAsync(next)).ModerationStatus.ShouldBe(ModerationStatus.Approved);
    }

    [Fact]
    public async Task Lifting_probation_lets_reports_publish_again()
    {
        var data = await ArrangeAsync();
        var owner = Guid.NewGuid();
        for (var i = 0; i < 3; i++)
        {
            await RemoveAsync((await SubmittedAsync(data, owner, northMeters: i * 10)).Id);
        }

        await WithUnitOfWorkAsync(() => Moderation.LiftProbationAsync(owner, Moderator));
        var next = await SubmittedAsync(data, owner);

        (await ReloadAsync(next)).ModerationStatus.ShouldBe(ModerationStatus.Approved);
    }

    [Fact]
    public async Task A_moderator_cannot_revise_their_own_report()
    {
        var data = await ArrangeAsync();
        var owner = Guid.NewGuid();
        var report = await SubmittedAsync(data, owner);

        var error = await Should.ThrowAsync<BusinessException>(() => ReviseAsync(report.Id, new ModerationRevision(false, ModerationReason.Spam), owner));

        error.Code.ShouldBe(ExceptionCodes.Moderation.OwnReport);
    }
}
