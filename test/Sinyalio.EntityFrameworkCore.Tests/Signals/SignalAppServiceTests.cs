using Volo.Abp.EntityFrameworkCore;
using Sinyalio.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Threading.Tasks;
using Shouldly;
using Sinyalio.Areas;
using Sinyalio.Data;
using Sinyalio.Dtos.Moderation;
using Sinyalio.Dtos.Reports;
using Sinyalio.Dtos.Signals;
using Sinyalio.Entities.Categories;
using Sinyalio.Enums;
using Sinyalio.Repositories.Areas;
using Sinyalio.Repositories.Reports;
using Sinyalio.Security;
using Sinyalio.Services.Moderation;
using Sinyalio.Services.Reports;
using Sinyalio.Services.Signals;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Data;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Validation;
using Xunit;

namespace Sinyalio.Signals;

public class SignalAppServiceTests : SinyalioIntegrationTestBase
{
    protected override bool ScreeningHoldsEveryReport => true;

    public SignalAppServiceTests(PostgisFixture database) : base(database)
    {
    }

    private ISignalAppService Signals => GetRequiredService<ISignalAppService>();
    private IModerationAppService Moderation => GetRequiredService<IModerationAppService>();
    private IMyReportAppService MyReports => GetRequiredService<IMyReportAppService>();

    private sealed record Arranged(AreaTestData City, Category Lighting);

    private async Task<Arranged> ArrangeAsync()
    {
        await GetRequiredService<CategoryDataSeedContributor>().SeedAsync(new DataSeedContext());
        var city = new AreaTestData();
        var areas = GetRequiredService<IAreaRepository>();
        await WithUnitOfWorkAsync(() => city.InsertAsync(a => areas.InsertAsync(a, autoSave: true)));
        var lighting = await WithUnitOfWorkAsync(() => GetRequiredService<IRepository<Category, Guid>>().GetAsync(c => c.Slug == "lighting"));
        return new Arranged(city, lighting);
    }

    /// <summary>
    /// Submitted by a new citizen each time, as independent people would (and clear of the daily limit). New reports are
    /// public; a private one stands for a report made private before that rule, so it is marked in the table.
    /// </summary>
    private Task<MyReportDto> SubmittedAsync(Arranged data, ReportVisibility visibility = ReportVisibility.Public, double north = 0) =>
        AsUserAsync(new TestUser(Guid.NewGuid(), $"citizen{Guid.NewGuid():N}", "Ayşe", "Yılmaz"), async () =>
        {
            var draft = await MyReports.CreateAsync(new ReportSaveDto
            {
                Title = "Sokak lambası yanmıyor",
                Description = visibility == ReportVisibility.Public ? "Akşamları sokak karanlık." : "Evimin önü, gizli kalsın.",
                CategoryId = data.Lighting.Id,
                ObservedAt = DateTime.UtcNow.AddHours(-1),
                Latitude = data.City.Latitude + north,
                Longitude = data.City.Longitude
            });
            if (visibility == ReportVisibility.Private)
            {
                await MarkPrivateAsync(draft.Id);
            }

            return await MyReports.SubmitAsync(draft.Id);
        });

    private Task MarkPrivateAsync(Guid reportId) => WithUnitOfWorkAsync(async () =>
    {
        var context = await GetRequiredService<IDbContextProvider<SinyalioDbContext>>().GetDbContextAsync();
        await context.Database.ExecuteSqlInterpolatedAsync($"UPDATE reports SET visibility = 'Private' WHERE id = {reportId}");
    });

    private Task<ModerationReportDto> ApproveAsync(Guid reportId, Guid? signalId = null) =>
        AsUserAsync(TestUsers.Moderator, () => Moderation.ApproveAsync(reportId, new ApproveReportDto { SignalId = signalId }));

    private static SignalListInput BoxAround(AreaTestData city) => new()
    {
        MinLatitude = city.Latitude - 0.05,
        MaxLatitude = city.Latitude + 0.05,
        MinLongitude = city.Longitude - 0.05,
        MaxLongitude = city.Longitude + 0.05
    };

    [Fact]
    public async Task Anyone_finds_published_signals_in_the_box_without_exact_places()
    {
        var data = await ArrangeAsync();
        var report = await SubmittedAsync(data);
        var approved = await ApproveAsync(report.Id);

        var list = await Signals.GetListAsync(BoxAround(data.City));

        var signal = list.Items.ShouldHaveSingleItem();
        signal.Id.ShouldBe(approved.SignalId!.Value);
        var stored = await WithUnitOfWorkAsync(() => GetRequiredService<IReportRepository>().GetAsync(report.Id));
        (signal.Latitude, signal.Longitude).ShouldBe((stored.PublicLocation.Y, stored.PublicLocation.X));
        (signal.Latitude, signal.Longitude).ShouldNotBe((report.Latitude, report.Longitude));
        (signal.ReportCount, signal.Status, signal.AreaPath).ShouldBe((1, SignalStatus.Emerging, data.City.Neighborhood.DisplayPath));
    }

    [Fact]
    public async Task An_earlier_private_report_counts_but_its_text_stays_hidden()
    {
        var data = await ArrangeAsync();
        var open = await ApproveAsync((await SubmittedAsync(data)).Id);
        await ApproveAsync((await SubmittedAsync(data, ReportVisibility.Private)).Id, open.SignalId);

        var detail = await Signals.GetAsync(open.SignalId!.Value);
        var reports = await Signals.GetReportsAsync(open.SignalId.Value, new PagedResultRequestDto());

        detail.ReportCount.ShouldBe(2);
        reports.TotalCount.ShouldBe(1);
        reports.Items.ShouldHaveSingleItem().Description.ShouldBe("Akşamları sokak karanlık.");
    }

    [Fact]
    public async Task A_citizen_flags_a_report_once_and_sees_it_marked()
    {
        var data = await ArrangeAsync();
        var report = await SubmittedAsync(data);
        var approved = await ApproveAsync(report.Id);
        var signalId = approved.SignalId!.Value;

        await AsUserAsync(TestUsers.OtherCitizen, () => Signals.FlagReportAsync(report.Id, new FlagReportDto { Reason = FlagReason.Misleading }));

        var seen = await AsUserAsync(TestUsers.OtherCitizen, () => Signals.GetReportsAsync(signalId, new PagedResultRequestDto()));
        (seen.Items.ShouldHaveSingleItem().FlaggedByMe, seen.Items[0].IsMine).ShouldBe((true, false));
        var anonymous = await Signals.GetReportsAsync(signalId, new PagedResultRequestDto());
        (anonymous.Items.ShouldHaveSingleItem().FlaggedByMe, anonymous.Items[0].IsMine).ShouldBe((false, false));
        await AsUserAsync(TestUsers.OtherCitizen, () => Should.ThrowAsync<AbpValidationException>(() =>
            Signals.FlagReportAsync(report.Id, new FlagReportDto { Reason = FlagReason.Other, Note = new string('x', 501) })));
    }

    [Fact]
    public async Task Unpublishing_through_the_api_takes_the_signal_off()
    {
        var data = await ArrangeAsync();
        var approved = await ApproveAsync((await SubmittedAsync(data)).Id);

        var unpublished = await AsUserAsync(TestUsers.Moderator, () =>
            Moderation.UnpublishAsync(approved.Id, new ModerationDecisionDto { Reason = ModerationReason.PersonalData, Note = "Plaka var." }));

        unpublished.SignalId.ShouldBeNull();
        unpublished.ModerationStatus.ShouldBe(ModerationStatus.Rejected);
        await Should.ThrowAsync<EntityNotFoundException>(() => Signals.GetAsync(approved.SignalId!.Value));
        (await Signals.GetListAsync(BoxAround(data.City))).TotalCount.ShouldBe(0);
    }

    [Fact]
    public async Task A_half_given_or_inverted_box_is_rejected()
    {
        await Should.ThrowAsync<AbpValidationException>(() => Signals.GetListAsync(new SignalListInput { MinLatitude = 39 }));
        await Should.ThrowAsync<AbpValidationException>(() => Signals.GetListAsync(new SignalListInput
        {
            MinLatitude = 40, MaxLatitude = 39, MinLongitude = 30, MaxLongitude = 31
        }));
    }

    [Fact]
    public async Task Map_results_are_capped_rather_than_refused()
    {
        var data = await ArrangeAsync();
        await ApproveAsync((await SubmittedAsync(data)).Id);
        var input = BoxAround(data.City);
        input.MaxResultCount = 10_000;

        (await Signals.GetListAsync(input)).Items.Count.ShouldBe(1);
    }

    [Fact]
    public async Task Moderators_see_candidates_and_can_approve_into_one()
    {
        var data = await ArrangeAsync();
        var first = await ApproveAsync((await SubmittedAsync(data)).Id);
        var second = await SubmittedAsync(data, north: 0.0005);

        var candidates = await AsUserAsync(TestUsers.Moderator, () => Moderation.GetSignalCandidatesAsync(second.Id));
        var approved = await ApproveAsync(second.Id, candidates.Items.ShouldHaveSingleItem().Id);

        candidates.Items[0].Id.ShouldBe(first.SignalId!.Value);
        approved.SignalId.ShouldBe(first.SignalId);
        (await Signals.GetAsync(first.SignalId.Value)).ReportCount.ShouldBe(2);
    }

    [Fact]
    public async Task Moving_a_report_through_the_api_starts_a_new_signal()
    {
        var data = await ArrangeAsync();
        var first = await ApproveAsync((await SubmittedAsync(data)).Id);
        var second = await ApproveAsync((await SubmittedAsync(data)).Id, first.SignalId);

        var moved = await AsUserAsync(TestUsers.Moderator, () => Moderation.MoveReportAsync(second.Id, new MoveReportDto()));

        moved.SignalId.ShouldNotBeNull().ShouldNotBe(first.SignalId!.Value);
        (await Signals.GetAsync(first.SignalId.Value)).ReportCount.ShouldBe(1);
    }

    [Fact]
    public async Task A_moderator_retitles_a_signal_and_writes_its_summary()
    {
        var data = await ArrangeAsync();
        var signalId = (await ApproveAsync((await SubmittedAsync(data)).Id)).SignalId!.Value;

        await AsUserAsync(TestUsers.Moderator, () => Signals.UpdateTextAsync(signalId, new UpdateSignalTextDto
        {
            Title = "  Cadde boyunca lambalar yanmıyor ",
            Summary = "Akşamları cadde karanlık; birkaç kişi aynı sorunu bildirdi."
        }));

        var signal = await Signals.GetAsync(signalId);
        (signal.Title, signal.Summary).ShouldBe(("Cadde boyunca lambalar yanmıyor", "Akşamları cadde karanlık; birkaç kişi aynı sorunu bildirdi."));
    }

    [Fact]
    public async Task A_signal_cannot_lose_its_title()
    {
        var data = await ArrangeAsync();
        var signalId = (await ApproveAsync((await SubmittedAsync(data)).Id)).SignalId!.Value;

        await AsUserAsync(TestUsers.Moderator, () => Should.ThrowAsync<AbpValidationException>(() =>
            Signals.UpdateTextAsync(signalId, new UpdateSignalTextDto { Title = " " })));
    }

    [Fact]
    public async Task An_area_s_figures_count_every_published_signal_in_it()
    {
        var data = await ArrangeAsync();
        await ApproveAsync((await SubmittedAsync(data)).Id);
        await ApproveAsync((await SubmittedAsync(data, north: 0.02)).Id);
        await SubmittedAsync(data, north: 0.04);

        var stats = await Signals.GetAreaStatsAsync(new SignalAreaStatsInput { AreaId = data.City.City.Id });

        (stats.Total, stats.Open, stats.Resolved, stats.ResolvedVotes).ShouldBe((2, 2, 0, 0));
        stats.NewPerDay.Length.ShouldBe(7);
        stats.NewPerDay.Sum().ShouldBe(2);
        var top = stats.TopCategories.ShouldHaveSingleItem();
        (top.CategoryId, top.Count).ShouldBe((data.Lighting.Id, 2));
    }
}
