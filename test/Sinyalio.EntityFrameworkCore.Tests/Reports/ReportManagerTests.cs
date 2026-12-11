using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Shouldly;
using Sinyalio.Areas;
using Sinyalio.Constants;
using Sinyalio.Data;
using Sinyalio.Entities.Categories;
using Sinyalio.Entities.Reports;
using Sinyalio.EntityFrameworkCore;
using Sinyalio.Enums;
using Sinyalio.Managers.Reports;
using Sinyalio.Repositories.Areas;
using Sinyalio.Repositories.Reports;
using Volo.Abp;
using Volo.Abp.Data;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.EntityFrameworkCore;
using Xunit;

namespace Sinyalio.Reports;

public class ReportManagerTests : SinyalioIntegrationTestBase
{
    protected override bool ScreeningHoldsEveryReport => true;

    public ReportManagerTests(PostgisFixture database) : base(database)
    {
    }

    private ReportManager Manager => GetRequiredService<ReportManager>();
    private IReportRepository Reports => GetRequiredService<IReportRepository>();

    private async Task<(AreaTestData City, Category Lighting, Category Noise, Category Pothole)> ArrangeAsync()
    {
        await GetRequiredService<CategoryDataSeedContributor>().SeedAsync(new DataSeedContext());
        var data = new AreaTestData();
        var areas = GetRequiredService<IAreaRepository>();
        await WithUnitOfWorkAsync(() => data.InsertAsync(a => areas.InsertAsync(a, autoSave: true)));
        var categories = await WithUnitOfWorkAsync(() => GetRequiredService<IRepository<Category, Guid>>().GetListAsync());
        return (data, categories.Single(c => c.Slug == "lighting"), categories.Single(c => c.Slug == "noise"),
            categories.Single(c => c.Slug == "pothole"));
    }

    private static ReportDraftInput Input(AreaTestData city, Category category, Guid? subCategoryId = null,
        double? latitude = null, DateTime? observedAt = null) => new(
        "Sokak lambası yanmıyor", "Üç gündür akşamları sokak karanlık.", category.Id, subCategoryId,
        observedAt ?? DateTime.UtcNow.AddHours(-2), latitude ?? city.Latitude, city.Longitude);

    private Task<Report> CreateAsync(Guid ownerId, ReportDraftInput input) =>
        WithUnitOfWorkAsync(() => Manager.CreateDraftAsync(ownerId, input));

    [Fact]
    public async Task A_new_report_is_public()
    {
        var (city, lighting, _, _) = await ArrangeAsync();

        var report = await CreateAsync(Guid.NewGuid(), Input(city, lighting));

        report.Visibility.ShouldBe(ReportVisibility.Public);
    }

    [Fact]
    public async Task Editing_a_report_made_private_before_keeps_it_private()
    {
        var (city, lighting, _, _) = await ArrangeAsync();
        var report = await CreateAsync(Guid.NewGuid(), Input(city, lighting));
        await WithUnitOfWorkAsync(async () =>
        {
            var context = await GetRequiredService<IDbContextProvider<SinyalioDbContext>>().GetDbContextAsync();
            await context.Database.ExecuteSqlInterpolatedAsync($"UPDATE reports SET visibility = 'Private' WHERE id = {report.Id}");
        });

        await WithUnitOfWorkAsync(async () =>
            await Manager.UpdateDraftAsync(await Reports.GetAsync(report.Id), Input(city, lighting)));

        (await WithUnitOfWorkAsync(() => Reports.GetAsync(report.Id))).Visibility.ShouldBe(ReportVisibility.Private);
    }

    [Fact]
    public async Task A_draft_is_placed_in_its_neighbourhood_with_a_coarser_public_point()
    {
        var (city, lighting, _, _) = await ArrangeAsync();

        var report = await CreateAsync(Guid.NewGuid(), Input(city, lighting));

        var stored = await WithUnitOfWorkAsync(() => Reports.GetAsync(report.Id));
        stored.AreaId.ShouldBe(city.Neighborhood.Id);
        stored.Location.Coordinate.Equals2D(city.Inside.Coordinate, 1e-9).ShouldBeTrue();
        stored.PublicLocation.Coordinate.Equals2D(city.Inside.Coordinate).ShouldBeFalse();
        stored.Status.ShouldBe(ReportStatus.Draft);
    }

    [Fact]
    public async Task A_sensitive_report_shows_its_neighbourhood_centre()
    {
        var (city, _, noise, _) = await ArrangeAsync();

        var report = await CreateAsync(Guid.NewGuid(), Input(city, noise, latitude: city.Latitude + 0.01));

        report.PublicLocation.Coordinate.Equals2D(city.Neighborhood.Center!.Coordinate, 1e-9).ShouldBeTrue();
    }

    [Fact]
    public async Task A_place_outside_every_area_is_refused()
    {
        var (city, lighting, _, _) = await ArrangeAsync();

        var error = await Should.ThrowAsync<BusinessException>(() =>
            CreateAsync(Guid.NewGuid(), Input(city, lighting) with { Latitude = city.Latitude + 1, Longitude = city.Longitude + 1 }));

        error.Code.ShouldBe(ExceptionCodes.Report.OutsideServiceArea);
    }

    [Fact]
    public async Task The_subcategory_must_belong_to_the_category()
    {
        var (city, lighting, _, pothole) = await ArrangeAsync();

        var error = await Should.ThrowAsync<BusinessException>(() => CreateAsync(Guid.NewGuid(), Input(city, lighting, pothole.Id)));
        error.Code.ShouldBe(ExceptionCodes.Report.InvalidCategory);

        (await Should.ThrowAsync<BusinessException>(() => CreateAsync(Guid.NewGuid(), Input(city, pothole))))
            .Code.ShouldBe(ExceptionCodes.Report.InvalidCategory);
    }

    [Theory]
    [InlineData(2)]
    [InlineData(-24 * 91)]
    public async Task The_observation_time_is_neither_ahead_nor_older_than_ninety_days(int hoursFromNow)
    {
        var (city, lighting, _, _) = await ArrangeAsync();

        var error = await Should.ThrowAsync<BusinessException>(() =>
            CreateAsync(Guid.NewGuid(), Input(city, lighting, observedAt: DateTime.UtcNow.AddHours(hoursFromNow))));

        error.Code.ShouldBe(ExceptionCodes.Report.InvalidObservedAt);
    }

    [Fact]
    public async Task Submitting_records_the_step_and_stops_at_the_daily_limit()
    {
        var (city, lighting, _, _) = await ArrangeAsync();
        var owner = Guid.NewGuid();

        for (var i = 0; i < 10; i++)
        {
            var draft = await CreateAsync(owner, Input(city, lighting));
            await WithUnitOfWorkAsync(async () => await Manager.SubmitAsync(await Reports.GetAsync(draft.Id)));
        }

        var last = await CreateAsync(owner, Input(city, lighting));
        var error = await Should.ThrowAsync<BusinessException>(() =>
            WithUnitOfWorkAsync(async () => await Manager.SubmitAsync(await Reports.GetAsync(last.Id))));
        error.Code.ShouldBe(ExceptionCodes.Report.DailyLimitReached);

        var events = await WithUnitOfWorkAsync(() => GetRequiredService<IRepository<ReportEvent, Guid>>()
            .GetListAsync(e => e.ReportId == last.Id));
        events.Select(e => e.Type).ShouldBe([ReportEventType.Created]);
    }

    [Fact]
    public async Task Withdrawing_records_who_did_it()
    {
        var (city, lighting, _, _) = await ArrangeAsync();
        var owner = Guid.NewGuid();
        var draft = await CreateAsync(owner, Input(city, lighting));
        await WithUnitOfWorkAsync(async () => await Manager.SubmitAsync(await Reports.GetAsync(draft.Id)));

        await WithUnitOfWorkAsync(async () => await Manager.WithdrawAsync(await Reports.GetAsync(draft.Id)));

        var events = await WithUnitOfWorkAsync(() => GetRequiredService<IRepository<ReportEvent, Guid>>()
            .GetListAsync(e => e.ReportId == draft.Id));
        events.OrderBy(e => e.OccurredAt).Select(e => e.Type)
            .ShouldBe([ReportEventType.Created, ReportEventType.Submitted, ReportEventType.Withdrawn]);
        events.ShouldAllBe(e => e.ActorId == owner);
    }
}
