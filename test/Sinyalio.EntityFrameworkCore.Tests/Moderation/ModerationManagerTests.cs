using System;
using System.Linq;
using System.Threading.Tasks;
using Shouldly;
using Sinyalio.Areas;
using Sinyalio.Constants;
using Sinyalio.Data;
using Sinyalio.Entities.Categories;
using Sinyalio.Entities.Moderation;
using Sinyalio.Entities.Reports;
using Sinyalio.Enums;
using Sinyalio.Managers.Moderation;
using Sinyalio.Managers.Reports;
using Sinyalio.Repositories.Areas;
using Sinyalio.Repositories.Moderation;
using Sinyalio.Repositories.Reports;
using Volo.Abp;
using Volo.Abp.Data;
using Volo.Abp.Domain.Repositories;
using Xunit;

namespace Sinyalio.Moderation;

public class ModerationManagerTests : SinyalioIntegrationTestBase
{
    private static readonly Guid Moderator = Guid.NewGuid();

    protected override bool ScreeningHoldsEveryReport => true;

    public ModerationManagerTests(PostgisFixture database) : base(database)
    {
    }

    private ModerationManager Moderation => GetRequiredService<ModerationManager>();
    private ReportManager ReportManager => GetRequiredService<ReportManager>();
    private IReportRepository Reports => GetRequiredService<IReportRepository>();
    private IModerationCaseRepository Cases => GetRequiredService<IModerationCaseRepository>();

    private sealed record Arranged(AreaTestData City, Category Lighting, Category Noise, Guid Owner);

    private async Task<Arranged> ArrangeAsync()
    {
        await GetRequiredService<CategoryDataSeedContributor>().SeedAsync(new DataSeedContext());
        var city = new AreaTestData();
        var areas = GetRequiredService<IAreaRepository>();
        await WithUnitOfWorkAsync(() => city.InsertAsync(a => areas.InsertAsync(a, autoSave: true)));
        var categories = await WithUnitOfWorkAsync(() => GetRequiredService<IRepository<Category, Guid>>().GetListAsync());
        return new Arranged(city, categories.Single(c => c.Slug == "lighting"), categories.Single(c => c.Slug == "noise"), Guid.NewGuid());
    }

    private Task<Report> DraftAsync(Arranged data) => WithUnitOfWorkAsync(() => ReportManager.CreateDraftAsync(data.Owner, new ReportDraftInput(
        "Sokak lambası yanmıyor", "Üç gündür akşamları sokak karanlık.", data.Lighting.Id, null, DateTime.UtcNow.AddHours(-2),
        ReportVisibility.Public, data.City.Latitude, data.City.Longitude)));

    private async Task<Report> SubmittedAsync(Arranged data)
    {
        var draft = await DraftAsync(data);
        await WithUnitOfWorkAsync(async () => await ReportManager.SubmitAsync(await Reports.GetAsync(draft.Id)));
        return await WithUnitOfWorkAsync(() => Reports.GetAsync(draft.Id));
    }

    private Task DecideAsync(Guid reportId, Func<Report, Task> decide) =>
        WithUnitOfWorkAsync(async () => await decide(await Reports.GetAsync(reportId)));

    [Fact]
    public async Task Submitting_opens_one_case_and_withdrawing_cancels_it()
    {
        var data = await ArrangeAsync();
        var report = await SubmittedAsync(data);

        (await WithUnitOfWorkAsync(() => Cases.FindOpenByReportAsync(report.Id))).ShouldNotBeNull();

        await WithUnitOfWorkAsync(async () => await ReportManager.WithdrawAsync(await Reports.GetAsync(report.Id)));

        (await WithUnitOfWorkAsync(() => Cases.FindOpenByReportAsync(report.Id))).ShouldBeNull();
        (await WithUnitOfWorkAsync(() => Cases.GetByReportAsync(report.Id))).ShouldHaveSingleItem()
            .Status.ShouldBe(ModerationCaseStatus.Cancelled);
    }

    [Fact]
    public async Task Approving_publishes_the_report_and_closes_its_case()
    {
        var data = await ArrangeAsync();
        var report = await SubmittedAsync(data);

        await DecideAsync(report.Id, r => Moderation.ApproveAsync(r, Moderator, null, null, "Teşekkürler"));

        (await WithUnitOfWorkAsync(() => Reports.GetAsync(report.Id))).ModerationStatus.ShouldBe(ModerationStatus.Approved);
        var decided = (await WithUnitOfWorkAsync(() => Cases.GetByReportAsync(report.Id))).ShouldHaveSingleItem();
        (decided.Status, decided.Decision, decided.ResolvedBy, decided.Note)
            .ShouldBe((ModerationCaseStatus.Resolved, ModerationDecision.Approved, Moderator, "Teşekkürler"));
    }

    [Fact]
    public async Task Nobody_decides_on_their_own_report()
    {
        var data = await ArrangeAsync();
        var report = await SubmittedAsync(data);

        var error = await Should.ThrowAsync<BusinessException>(() => DecideAsync(report.Id, r => Moderation.ApproveAsync(r, data.Owner, null, null, null)));

        error.Code.ShouldBe(ExceptionCodes.Moderation.OwnReport);
    }

    [Fact]
    public async Task A_report_is_decided_once_and_not_after_it_was_withdrawn()
    {
        var data = await ArrangeAsync();
        var decided = await SubmittedAsync(data);
        await DecideAsync(decided.Id, r => Moderation.RejectAsync(r, Moderator, ModerationReason.Spam, null));
        var withdrawn = await SubmittedAsync(data);
        await WithUnitOfWorkAsync(async () => await ReportManager.WithdrawAsync(await Reports.GetAsync(withdrawn.Id)));

        foreach (var id in new[] { decided.Id, withdrawn.Id })
        {
            var error = await Should.ThrowAsync<BusinessException>(() => DecideAsync(id, r => Moderation.ApproveAsync(r, Moderator, null, null, null)));
            error.Code.ShouldBe(ExceptionCodes.Moderation.NotPending);
        }
    }

    [Fact]
    public async Task Other_reasons_and_requests_for_changes_need_a_note()
    {
        var data = await ArrangeAsync();
        var report = await SubmittedAsync(data);

        (await Should.ThrowAsync<BusinessException>(() => DecideAsync(report.Id, r => Moderation.RejectAsync(r, Moderator, ModerationReason.Other, "  "))))
            .Code.ShouldBe(ExceptionCodes.Moderation.NoteRequired);
        (await Should.ThrowAsync<BusinessException>(() => DecideAsync(report.Id, r => Moderation.RequestChangesAsync(r, Moderator, ModerationReason.InsufficientDetail, ""))))
            .Code.ShouldBe(ExceptionCodes.Moderation.NoteRequired);
    }

    [Fact]
    public async Task Moving_a_report_into_a_sensitive_category_shows_only_its_neighbourhood()
    {
        var data = await ArrangeAsync();
        var report = await SubmittedAsync(data);

        await DecideAsync(report.Id, r => Moderation.ApproveAsync(r, Moderator, data.Noise.Id, null, null));

        var stored = await WithUnitOfWorkAsync(() => Reports.GetAsync(report.Id));
        stored.CategoryId.ShouldBe(data.Noise.Id);
        stored.PublicLocation.Coordinate.Equals2D(data.City.Neighborhood.Center!.Coordinate, 1e-9).ShouldBeTrue();
    }

    [Fact]
    public async Task Changes_go_back_to_the_owner_and_a_new_submission_gets_a_new_case()
    {
        var data = await ArrangeAsync();
        var report = await SubmittedAsync(data);

        await DecideAsync(report.Id, r => Moderation.RequestChangesAsync(r, Moderator, ModerationReason.InsufficientDetail, "Hangi sokak?"));
        var returned = await WithUnitOfWorkAsync(() => Reports.GetAsync(report.Id));
        (returned.Status, returned.ModerationStatus, returned.ModerationNote)
            .ShouldBe((ReportStatus.Draft, ModerationStatus.ChangesRequested, "Hangi sokak?"));

        await WithUnitOfWorkAsync(async () => await ReportManager.SubmitAsync(await Reports.GetAsync(report.Id)));

        var cases = await WithUnitOfWorkAsync(() => Cases.GetByReportAsync(report.Id));
        cases.Count.ShouldBe(2);
        cases[0].Status.ShouldBe(ModerationCaseStatus.Open);
        cases[1].Decision.ShouldBe(ModerationDecision.ChangesRequested);
    }

    [Fact]
    public async Task The_queue_holds_reports_waiting_in_the_chosen_city_and_category_oldest_first()
    {
        var data = await ArrangeAsync();
        var first = await SubmittedAsync(data);
        var second = await SubmittedAsync(data);
        await DraftAsync(data);
        var decided = await SubmittedAsync(data);
        await DecideAsync(decided.Id, r => Moderation.ApproveAsync(r, Moderator, null, null, null));
        var otherCity = await ArrangeAsync();
        await SubmittedAsync(otherCity);

        ModerationQueueQuery Waiting(Guid? categoryId) => new(ModerationQueueView.NeedsReview, data.City.City.Id, categoryId, DateTime.UtcNow);
        var queue = await WithUnitOfWorkAsync(() => Cases.GetQueueAsync(Waiting(null), 0, 10));
        var count = await WithUnitOfWorkAsync(() => Cases.CountQueueAsync(Waiting(null)));
        var noise = await WithUnitOfWorkAsync(() => Cases.CountQueueAsync(Waiting(data.Noise.Id)));

        queue.Select(e => e.Report.Id).ShouldBe([first.Id, second.Id]);
        count.ShouldBe(2);
        noise.ShouldBe(0);
    }
}
