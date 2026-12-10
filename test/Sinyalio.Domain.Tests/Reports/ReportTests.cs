using System;
using Shouldly;
using Sinyalio.Constants;
using Sinyalio.Enums;
using Volo.Abp;
using Xunit;

namespace Sinyalio.Reports;

public class ReportTests
{
    private static readonly DateTime Now = new(2026, 12, 10, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void A_new_report_is_a_draft_nobody_moderates_yet()
    {
        var report = ReportTestData.Draft();

        report.Status.ShouldBe(ReportStatus.Draft);
        report.ModerationStatus.ShouldBe(ModerationStatus.NotSubmitted);
        report.SubmittedAt.ShouldBeNull();
    }

    [Fact]
    public void Submitting_queues_the_report_for_moderation()
    {
        var report = ReportTestData.Draft();

        report.Submit(Now);

        report.Status.ShouldBe(ReportStatus.Submitted);
        report.ModerationStatus.ShouldBe(ModerationStatus.Pending);
        report.SubmittedAt.ShouldBe(Now);
    }

    [Fact]
    public void A_submitted_report_can_no_longer_be_changed()
    {
        var report = ReportTestData.Draft();
        report.Submit(Now);

        Code(() => report.UpdateDraft(ReportTestData.Content("Yeni başlık"), ReportTestData.Placement())).ShouldBe(ExceptionCodes.Report.NotEditable);
        Code(() => report.Submit(Now)).ShouldBe(ExceptionCodes.Report.NotEditable);
        Code(() => report.AddAttachment(ReportTestData.Attachment(report.Id), 4)).ShouldBe(ExceptionCodes.Report.NotEditable);
    }

    [Fact]
    public void A_withdrawn_report_stays_withdrawn()
    {
        var report = ReportTestData.Draft();
        report.Submit(Now);

        report.Withdraw(Now.AddHours(1));

        report.Status.ShouldBe(ReportStatus.Withdrawn);
        report.WithdrawnAt.ShouldBe(Now.AddHours(1));
        Code(() => report.Submit(Now)).ShouldBe(ExceptionCodes.Report.NotEditable);
        Code(() => report.Withdraw(Now)).ShouldBe(ExceptionCodes.Report.NotWithdrawable);
    }

    [Fact]
    public void A_draft_is_deleted_rather_than_withdrawn()
    {
        Code(() => ReportTestData.Draft().Withdraw(Now)).ShouldBe(ExceptionCodes.Report.NotWithdrawable);
    }

    [Fact]
    public void A_draft_takes_attachments_up_to_the_limit_and_lets_them_go()
    {
        var report = ReportTestData.Draft();
        var first = ReportTestData.Attachment(report.Id, "a");
        report.AddAttachment(first, 2);
        report.AddAttachment(ReportTestData.Attachment(report.Id, "b"), 2);

        Code(() => report.AddAttachment(ReportTestData.Attachment(report.Id, "c"), 2)).ShouldBe(ExceptionCodes.Report.TooManyAttachments);

        report.RemoveAttachment(first.Id);
        report.Attachments.Count.ShouldBe(1);
    }

    [Fact]
    public void The_same_photo_is_attached_only_once()
    {
        var report = ReportTestData.Draft();
        report.AddAttachment(ReportTestData.Attachment(report.Id, "a"), 4);

        Code(() => report.AddAttachment(ReportTestData.Attachment(report.Id, "a"), 4)).ShouldBe(ExceptionCodes.Report.DuplicateAttachment);
    }

    [Fact]
    public void Updating_a_draft_replaces_its_content_and_place()
    {
        var report = ReportTestData.Draft();
        var placement = ReportTestData.Placement();

        report.UpdateDraft(ReportTestData.Content("Çukur büyüyor"), placement);

        report.Title.ShouldBe("Çukur büyüyor");
        report.AreaId.ShouldBe(placement.AreaId);
    }

    private static string? Code(Action action) => Should.Throw<BusinessException>(action).Code;
}
