using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Shouldly;
using Sinyalio.Entities.Notifications;
using Sinyalio.Enums;
using Sinyalio.Managers.Signals;
using Sinyalio.Signals;
using Volo.Abp.Domain.Repositories;
using Xunit;

namespace Sinyalio.Notifications;

public class NotificationFlowTests : SignalIntegrationTestBase
{
    public NotificationFlowTests(PostgisFixture database) : base(database)
    {
    }

    private Task<List<Notification>> NotificationsOfAsync(Guid userId) => WithUnitOfWorkAsync(async () =>
        (await GetRequiredService<IRepository<Notification, Guid>>().GetListAsync(n => n.UserId == userId))
        .OrderBy(n => n.CreationTime).ToList());

    [Fact]
    public async Task Approving_a_report_tells_its_owner()
    {
        var data = await ArrangeAsync();
        var owner = Guid.NewGuid();
        var report = await SubmittedAsync(data, owner);

        await ApproveAsync(report);

        var signal = await SignalOfAsync(report);
        var notification = (await NotificationsOfAsync(owner)).ShouldHaveSingleItem();
        (notification.Type, notification.SubjectId, notification.Subject, notification.SignalId, notification.EmailStatus)
            .ShouldBe((NotificationType.ReportApproved, report.Id, report.Title, (Guid?)signal.Id, EmailStatus.Pending));
    }

    [Fact]
    public async Task A_person_who_turned_mail_off_gets_the_notification_but_no_mail()
    {
        var data = await ArrangeAsync();
        var owner = Guid.NewGuid();
        await WithUnitOfWorkAsync(() => GetRequiredService<IRepository<NotificationPreference, Guid>>()
            .InsertAsync(new NotificationPreference(owner, emailEnabled: false), autoSave: true));
        var report = await SubmittedAsync(data, owner);

        await ApproveAsync(report);

        (await NotificationsOfAsync(owner)).ShouldHaveSingleItem().EmailStatus.ShouldBe(EmailStatus.None);
    }

    [Fact]
    public async Task Rejecting_a_report_tells_its_owner()
    {
        var data = await ArrangeAsync();
        var owner = Guid.NewGuid();
        var report = await SubmittedAsync(data, owner);

        await WithUnitOfWorkAsync(async () =>
            await Moderation.RejectAsync(await Reports.GetAsync(report.Id), Moderator, ModerationReason.Spam, null));

        var notification = (await NotificationsOfAsync(owner)).ShouldHaveSingleItem();
        (notification.Type, notification.SignalId).ShouldBe((NotificationType.ReportRejected, (Guid?)null));
    }

    [Fact]
    public async Task Moving_a_report_tells_its_owner_where_it_went()
    {
        var data = await ArrangeAsync();
        var owner = Guid.NewGuid();
        var report = await SubmittedAsync(data, owner);
        await ApproveAsync(report);
        var first = await SignalOfAsync(report);

        await WithUnitOfWorkAsync(async () => await Moderation.MoveAsync(await Reports.GetAsync(report.Id), Moderator, null));

        var second = await SignalOfAsync(report);
        second.Id.ShouldNotBe(first.Id);
        var moved = (await NotificationsOfAsync(owner)).Single(n => n.Type == NotificationType.ReportMoved);
        moved.SignalId.ShouldBe(second.Id);
    }

    [Fact]
    public async Task Followers_hear_when_a_signal_becomes_active()
    {
        var data = await ArrangeAsync();
        var owner = Guid.NewGuid();
        var report = await SubmittedAsync(data, owner);
        await ApproveAsync(report);
        var signal = await SignalOfAsync(report);
        var participation = GetRequiredService<SignalParticipationManager>();
        var follower = Guid.NewGuid();
        await WithUnitOfWorkAsync(async () => await participation.FollowAsync(await Signals.GetAsync(signal.Id), follower));

        foreach (var person in new[] { Guid.NewGuid(), Guid.NewGuid() })
        {
            await WithUnitOfWorkAsync(async () => await participation.ConfirmAsync(
                await Signals.GetAsync(signal.Id), person, ConfirmationType.Experiencing, null, null));
        }

        foreach (var person in new[] { owner, follower })
        {
            var changed = (await NotificationsOfAsync(person)).Single(n => n.Type == NotificationType.SignalStatusChanged);
            (changed.SubjectId, changed.SignalStatus).ShouldBe((signal.Id, (SignalStatus?)SignalStatus.Active));
        }
    }
}
