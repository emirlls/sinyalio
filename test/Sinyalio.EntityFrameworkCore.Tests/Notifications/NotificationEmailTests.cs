using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using Shouldly;
using Sinyalio.Constants;
using Sinyalio.Emailing;
using Sinyalio.Entities.Notifications;
using Sinyalio.Enums;
using Volo.Abp;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Emailing;
using Volo.Abp.Identity;
using Xunit;
using IdentityUser = Volo.Abp.Identity.IdentityUser;

namespace Sinyalio.Notifications;

public class NotificationEmailTests : SinyalioIntegrationTestBase
{
    public NotificationEmailTests(PostgisFixture database) : base(database)
    {
    }

    private NotificationEmailSender Sender => GetRequiredService<NotificationEmailSender>();
    private CapturingEmailSender Mails => (CapturingEmailSender)GetRequiredService<IEmailSender>();
    private IRepository<Notification, Guid> Notifications => GetRequiredService<IRepository<Notification, Guid>>();

    private async Task<IdentityUser> ConfirmedUserAsync()
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        return await WithUnitOfWorkAsync(async () =>
        {
            var userManager = GetRequiredService<IdentityUserManager>();
            var user = new IdentityUser(Guid.NewGuid(), $"user{suffix}", $"user{suffix}@example.com");
            (await userManager.CreateAsync(user, "Passw0rd!x")).CheckErrors();
            user.SetEmailConfirmed(true);
            await userManager.UpdateAsync(user);
            return user;
        });
    }

    private Task<Notification> PendingAsync(Guid userId, Guid subjectId) => WithUnitOfWorkAsync(() =>
        Notifications.InsertAsync(new Notification(Guid.NewGuid(), userId, NotificationType.ReportApproved, subjectId,
            "Cadde lambaları yanmıyor", Guid.NewGuid(), null, emailWanted: true), autoSave: true));

    private Task<Notification> ReloadAsync(Notification notification) => WithUnitOfWorkAsync(() => Notifications.GetAsync(notification.Id));

    [Fact]
    public async Task A_pending_mail_is_sent_once()
    {
        var user = await ConfirmedUserAsync();
        var reportId = Guid.NewGuid();
        var notification = await PendingAsync(user.Id, reportId);

        await Sender.SendPendingAsync();
        await Sender.SendPendingAsync();

        (await ReloadAsync(notification)).EmailStatus.ShouldBe(EmailStatus.Sent);
        var mail = Mails.Sent.Where(m => m.To.ToString() == user.Email).ShouldHaveSingleItem();
        mail.Body.ShouldContain($"{SinyalioIntegrationTestModule.ClientUrl}/reports/{reportId}");
        mail.Body.ShouldContain("Cadde lambaları yanmıyor");
    }

    [Fact]
    public async Task A_notification_deleted_during_a_pass_does_not_stop_the_others()
    {
        var user = await ConfirmedUserAsync();
        var first = await PendingAsync(user.Id, Guid.NewGuid());
        var deleted = await PendingAsync(user.Id, Guid.NewGuid());
        var last = await PendingAsync(user.Id, Guid.NewGuid());
        GetRequiredService<MailFailures>().BeforeSend[first.Id] = () => WithUnitOfWorkAsync(() =>
            Notifications.DeleteAsync(deleted.Id, autoSave: true));

        await Sender.SendPendingAsync();

        (await ReloadAsync(first)).EmailStatus.ShouldBe(EmailStatus.Sent);
        (await ReloadAsync(last)).EmailStatus.ShouldBe(EmailStatus.Sent);
    }

    [Fact]
    public async Task A_failing_mail_is_retried_and_then_given_up()
    {
        var user = await ConfirmedUserAsync();
        var notification = await PendingAsync(user.Id, Guid.NewGuid());
        GetRequiredService<MailFailures>().FailFor[notification.Id] = 0;

        for (var pass = 1; pass < NotificationConstants.MaxEmailAttempts; pass++)
        {
            await Sender.SendPendingAsync();
        }

        (await ReloadAsync(notification)).EmailStatus.ShouldBe(EmailStatus.Pending);
        await Sender.SendPendingAsync();
        var given = await ReloadAsync(notification);
        (given.EmailStatus, given.EmailAttempts).ShouldBe((EmailStatus.Failed, NotificationConstants.MaxEmailAttempts));
    }

    [Fact]
    public async Task A_person_without_a_confirmed_address_is_skipped_without_retrying()
    {
        var notification = await PendingAsync(Guid.NewGuid(), Guid.NewGuid());

        await Sender.SendPendingAsync();

        (await ReloadAsync(notification)).EmailStatus.ShouldBe(EmailStatus.Sent);
    }
}
