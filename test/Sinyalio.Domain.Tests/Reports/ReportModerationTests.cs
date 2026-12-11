using System;
using System.Linq;
using Shouldly;
using Sinyalio.Constants;
using Sinyalio.Entities.Reports;
using Sinyalio.Enums;
using Sinyalio.Events.Reports;
using Volo.Abp;
using Xunit;

namespace Sinyalio.Reports;

public class ReportModerationTests
{
    private static readonly DateTime Now = new(2026, 12, 10, 12, 0, 0, DateTimeKind.Utc);

    private static Report Submitted()
    {
        var report = ReportTestData.Draft();
        report.Submit(Now);
        return report;
    }

    [Fact]
    public void Submitting_and_withdrawing_tell_the_rest_of_the_system()
    {
        var report = ReportTestData.Draft();

        report.Submit(Now);
        report.Withdraw(Now);

        var events = report.GetLocalEvents().Select(e => e.EventData).ToList();
        events.OfType<ReportSubmittedEvent>().ShouldHaveSingleItem().ReportId.ShouldBe(report.Id);
        events.OfType<ReportWithdrawnEvent>().ShouldHaveSingleItem().ReportId.ShouldBe(report.Id);
    }

    [Fact]
    public void Approving_publishes_the_report()
    {
        var report = Submitted();

        report.Approve();

        report.Status.ShouldBe(ReportStatus.Submitted);
        report.ModerationStatus.ShouldBe(ModerationStatus.Approved);
    }

    [Fact]
    public void Rejecting_keeps_the_reason_for_the_owner()
    {
        var report = Submitted();

        report.Reject(ModerationReason.PersonalData, "Plaka görünüyor.");

        report.ModerationStatus.ShouldBe(ModerationStatus.Rejected);
        report.ModerationReason.ShouldBe(ModerationReason.PersonalData);
        report.ModerationNote.ShouldBe("Plaka görünüyor.");
    }

    [Fact]
    public void Asking_for_changes_hands_the_report_back_as_a_draft_until_it_is_sent_again()
    {
        var report = Submitted();

        report.RequestChanges(ModerationReason.InsufficientDetail, "Hangi sokak?");

        report.Status.ShouldBe(ReportStatus.Draft);
        report.ModerationStatus.ShouldBe(ModerationStatus.ChangesRequested);
        report.ModerationNote.ShouldBe("Hangi sokak?");
        report.UpdateDraft(ReportTestData.Content("Sokak lambası yanmıyor, Ali sokak"), ReportTestData.Placement());

        report.Submit(Now.AddHours(1));

        report.ModerationStatus.ShouldBe(ModerationStatus.Pending);
        report.ModerationReason.ShouldBeNull();
        report.ModerationNote.ShouldBeNull();
    }

    [Fact]
    public void Reclassifying_changes_the_category_and_the_public_place()
    {
        var report = Submitted();
        var category = Guid.NewGuid();
        var neighbourhoodCentre = ReportTestData.Point(30.5, 39.8);

        report.Reclassify(category, null, neighbourhoodCentre);

        report.CategoryId.ShouldBe(category);
        report.SubCategoryId.ShouldBeNull();
        report.PublicLocation.ShouldBe(neighbourhoodCentre);
    }

    [Fact]
    public void A_draft_or_a_withdrawn_report_gets_no_decision()
    {
        var draft = ReportTestData.Draft();
        var withdrawn = Submitted();
        withdrawn.Withdraw(Now);

        foreach (var report in new[] { draft, withdrawn })
        {
            Should.Throw<BusinessException>(report.Approve).Code.ShouldBe(ExceptionCodes.Moderation.NotDecidable);
            Should.Throw<BusinessException>(() => report.Reject(ModerationReason.Spam, null)).Code.ShouldBe(ExceptionCodes.Moderation.NotDecidable);
            Should.Throw<BusinessException>(() => report.RequestChanges(ModerationReason.Other, "x"))
                .Code.ShouldBe(ExceptionCodes.Moderation.NotPending);
        }
    }

    [Fact]
    public void A_published_report_can_be_taken_down_and_published_again()
    {
        var report = Submitted();
        report.Approve();
        Should.Throw<BusinessException>(report.Approve).Code.ShouldBe(ExceptionCodes.Moderation.NotDecidable);

        report.Reject(ModerationReason.PersonalData, "  Plaka görünüyor. ");
        (report.ModerationStatus, report.ModerationReason, report.ModerationNote)
            .ShouldBe((ModerationStatus.Rejected, (ModerationReason?)ModerationReason.PersonalData, "Plaka görünüyor."));
        Should.Throw<BusinessException>(() => report.Reject(ModerationReason.Spam, null)).Code.ShouldBe(ExceptionCodes.Moderation.NotDecidable);

        report.Approve();
        (report.ModerationStatus, report.ModerationReason, report.ModerationNote)
            .ShouldBe((ModerationStatus.Approved, (ModerationReason?)null, (string?)null));
    }

    [Fact]
    public void A_report_handed_back_for_changes_can_still_be_published_as_it_is()
    {
        var report = Submitted();
        report.RequestChanges(ModerationReason.InsufficientDetail, "Hangi sokak?");

        report.Approve();

        (report.Status, report.ModerationStatus).ShouldBe((ReportStatus.Submitted, ModerationStatus.Approved));
    }
}
