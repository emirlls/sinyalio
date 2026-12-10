using System;
using Shouldly;
using Sinyalio.Constants;
using Sinyalio.Entities.Notifications;
using Sinyalio.Enums;
using Xunit;

namespace Sinyalio.Notifications;

public class NotificationTests
{
    private static readonly DateTime Now = new(2026, 12, 10, 12, 0, 0, DateTimeKind.Utc);

    private static Notification New(bool emailWanted = true, string? subject = "Cadde lambaları yanmıyor") =>
        new(Guid.NewGuid(), Guid.NewGuid(), NotificationType.ReportApproved, Guid.NewGuid(), subject, Guid.NewGuid(), null, emailWanted);

    [Fact]
    public void A_wanted_mail_waits_to_be_sent()
    {
        New().EmailStatus.ShouldBe(EmailStatus.Pending);
        New(emailWanted: false).EmailStatus.ShouldBe(EmailStatus.None);
    }

    [Fact]
    public void A_sent_mail_is_not_sent_again()
    {
        var notification = New();

        notification.EmailSent();

        notification.EmailStatus.ShouldBe(EmailStatus.Sent);
    }

    [Fact]
    public void A_mail_is_given_up_after_the_last_attempt()
    {
        var notification = New();
        for (var i = 1; i < NotificationConstants.MaxEmailAttempts; i++)
        {
            notification.EmailFailed();
        }

        notification.EmailStatus.ShouldBe(EmailStatus.Pending);
        notification.EmailFailed();
        (notification.EmailStatus, notification.EmailAttempts).ShouldBe((EmailStatus.Failed, NotificationConstants.MaxEmailAttempts));
    }

    [Fact]
    public void Read_time_is_kept_from_the_first_read()
    {
        var notification = New();

        notification.MarkRead(Now);
        notification.MarkRead(Now.AddHours(1));

        (notification.IsRead, notification.ReadTime).ShouldBe((true, Now));
    }

    [Fact]
    public void An_overlong_subject_is_shortened()
    {
        New(subject: new string('a', NotificationConstants.SubjectMaxLength + 10)).Subject!.Length
            .ShouldBe(NotificationConstants.SubjectMaxLength);
    }
}
