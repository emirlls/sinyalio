using System;
using System.Linq;
using System.Threading.Tasks;
using Shouldly;
using Sinyalio.Entities.Moderation;
using Sinyalio.Entities.Notifications;
using Sinyalio.Dtos.Reports;
using Sinyalio.Enums;
using Sinyalio.Security;
using Sinyalio.Services.Reports;
using Sinyalio.Repositories.Moderation;
using Sinyalio.Signals;
using Volo.Abp.Domain.Repositories;
using Xunit;

namespace Sinyalio.Moderation;

/// <summary>A submitted report is published at once unless screening holds it for a moderator.</summary>
public class PublishFirstTests : SignalIntegrationTestBase
{
    protected override bool ScreeningHoldsEveryReport => false;

    public PublishFirstTests(PostgisFixture database) : base(database)
    {
    }

    private IModerationCaseRepository Cases => GetRequiredService<IModerationCaseRepository>();

    private Task<ModerationCase> OnlyCaseOfAsync(Guid reportId) =>
        WithUnitOfWorkAsync(async () => (await Cases.GetByReportAsync(reportId)).ShouldHaveSingleItem());

    [Fact]
    public async Task A_clean_report_is_published_when_submitted()
    {
        var data = await ArrangeAsync();
        var owner = Guid.NewGuid();

        var report = await SubmittedAsync(data, owner);

        (await WithUnitOfWorkAsync(() => Reports.GetAsync(report.Id))).ModerationStatus.ShouldBe(ModerationStatus.Approved);
        await SignalOfAsync(report);
        var decided = await OnlyCaseOfAsync(report.Id);
        (decided.Status, decided.Decision, decided.ResolvedBy)
            .ShouldBe((ModerationCaseStatus.Resolved, (ModerationDecision?)ModerationDecision.AutoPublished, (Guid?)null));
        var notifications = await WithUnitOfWorkAsync(() =>
            GetRequiredService<IRepository<Notification, Guid>>().GetListAsync(n => n.UserId == owner));
        notifications.ShouldHaveSingleItem().Type.ShouldBe(NotificationType.ReportApproved);
    }

    [Fact]
    public async Task Submitting_through_the_api_returns_the_report_as_screening_left_it()
    {
        var data = await ArrangeAsync();
        var citizen = new TestUser(Guid.NewGuid(), $"citizen{Guid.NewGuid():N}", "Ayşe", "Yılmaz");
        var myReports = GetRequiredService<IMyReportAppService>();

        var submitted = await AsUserAsync(citizen, async () =>
        {
            var draft = await myReports.CreateAsync(new ReportSaveDto
            {
                Title = "Sokak lambası yanmıyor",
                Description = "Üç gündür akşamları sokak karanlık.",
                CategoryId = data.Lighting.Id,
                ObservedAt = DateTime.UtcNow.AddHours(-1),
                Visibility = ReportVisibility.Public,
                Latitude = data.City.Latitude,
                Longitude = data.City.Longitude
            });
            return await myReports.SubmitAsync(draft.Id);
        });

        submitted.ModerationStatus.ShouldBe(ModerationStatus.Approved);
    }

    [Fact]
    public async Task A_report_with_a_phone_number_waits_for_a_moderator()
    {
        var data = await ArrangeAsync();

        var report = await SubmittedAsync(data, description: "Bilgi için arayın: 0532 123 45 67");

        (await WithUnitOfWorkAsync(() => Reports.GetAsync(report.Id))).ModerationStatus.ShouldBe(ModerationStatus.Pending);
        var held = await OnlyCaseOfAsync(report.Id);
        (held.Status, held.Reasons).ShouldBe((ModerationCaseStatus.Open, ScreeningFlag.PersonalData));
    }

    [Fact]
    public async Task The_sixth_report_within_an_hour_waits()
    {
        var data = await ArrangeAsync();
        var owner = Guid.NewGuid();
        var reports = new System.Collections.Generic.List<Sinyalio.Entities.Reports.Report>();
        for (var i = 0; i < 6; i++)
        {
            reports.Add(await SubmittedAsync(data, owner, northMeters: i * 10));
        }

        foreach (var published in reports.Take(5))
        {
            (await WithUnitOfWorkAsync(() => Reports.GetAsync(published.Id))).ModerationStatus.ShouldBe(ModerationStatus.Approved);
        }

        var held = await OnlyCaseOfAsync(reports[5].Id);
        held.Status.ShouldBe(ModerationCaseStatus.Open);
        held.Reasons.HasFlag(ScreeningFlag.Burst).ShouldBeTrue();
    }

    [Fact]
    public async Task A_report_on_probation_waits()
    {
        var data = await ArrangeAsync();
        var owner = Guid.NewGuid();
        await WithUnitOfWorkAsync(async () =>
        {
            var standing = new ModerationStanding(owner);
            standing.RecordRemoval(threshold: 1);
            await GetRequiredService<IRepository<ModerationStanding, Guid>>().InsertAsync(standing);
        });

        var report = await SubmittedAsync(data, owner);

        var held = await OnlyCaseOfAsync(report.Id);
        (held.Status, held.Reasons).ShouldBe((ModerationCaseStatus.Open, ScreeningFlag.Probation));
    }

    [Fact]
    public async Task A_published_report_joins_a_matching_signal()
    {
        var data = await ArrangeAsync();

        var first = await SubmittedAsync(data);
        var second = await SubmittedAsync(data, northMeters: 40);

        (await SignalOfAsync(second)).Id.ShouldBe((await SignalOfAsync(first)).Id);
        var link = (await WithUnitOfWorkAsync(() => Signals.FindActiveLinkAsync(second.Id))).ShouldNotBeNull();
        link.LinkType.ShouldBe(SignalLinkType.Automatic);
        link.MatchScore.ShouldNotBeNull().ShouldBeGreaterThanOrEqualTo(0.75);
    }
}
