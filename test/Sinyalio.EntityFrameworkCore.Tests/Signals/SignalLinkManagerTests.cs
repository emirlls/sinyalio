using System;
using System.Linq;
using System.Threading.Tasks;
using NetTopologySuite.Geometries;
using Shouldly;
using Sinyalio.Areas;
using Sinyalio.Constants;
using Sinyalio.Data;
using Sinyalio.Entities.Categories;
using Sinyalio.Entities.Reports;
using Sinyalio.Entities.Signals;
using Sinyalio.Enums;
using Sinyalio.Managers.Moderation;
using Sinyalio.Managers.Reports;
using Sinyalio.Repositories.Areas;
using Sinyalio.Repositories.Reports;
using Sinyalio.Repositories.Signals;
using Volo.Abp;
using Volo.Abp.Data;
using Volo.Abp.Domain.Repositories;
using Xunit;

namespace Sinyalio.Signals;

public class SignalLinkManagerTests : SinyalioIntegrationTestBase
{
    private const double DegreesPer100Meters = 0.0009;
    private static readonly Guid Moderator = Guid.NewGuid();

    public SignalLinkManagerTests(PostgisFixture database) : base(database)
    {
    }

    private ModerationManager Moderation => GetRequiredService<ModerationManager>();
    private ReportManager ReportManager => GetRequiredService<ReportManager>();
    private IReportRepository Reports => GetRequiredService<IReportRepository>();
    private ISignalRepository Signals => GetRequiredService<ISignalRepository>();

    private sealed record Arranged(AreaTestData City, Category Lighting, Category Roads);

    private async Task<Arranged> ArrangeAsync()
    {
        await GetRequiredService<CategoryDataSeedContributor>().SeedAsync(new DataSeedContext());
        var city = new AreaTestData();
        var areas = GetRequiredService<IAreaRepository>();
        await WithUnitOfWorkAsync(() => city.InsertAsync(a => areas.InsertAsync(a, autoSave: true)));
        var categories = await WithUnitOfWorkAsync(() => GetRequiredService<IRepository<Category, Guid>>().GetListAsync());
        return new Arranged(city, categories.Single(c => c.Slug == "lighting"), categories.Single(c => c.Slug == "roads"));
    }

    /// <summary>A submitted report <paramref name="northMeters"/> north of the test point.</summary>
    private async Task<Report> SubmittedAsync(Arranged data, Guid? owner = null, double northMeters = 0, Category? category = null,
        int observedDaysAgo = 1)
    {
        var draft = await WithUnitOfWorkAsync(() => ReportManager.CreateDraftAsync(owner ?? Guid.NewGuid(), new ReportDraftInput(
            "Sokak lambası yanmıyor", "Üç gündür akşamları sokak karanlık.", (category ?? data.Lighting).Id, null,
            DateTime.UtcNow.AddDays(-observedDaysAgo), ReportVisibility.Public,
            data.City.Latitude + northMeters / 100 * DegreesPer100Meters, data.City.Longitude)));
        await WithUnitOfWorkAsync(async () => await ReportManager.SubmitAsync(await Reports.GetAsync(draft.Id)));
        return draft;
    }

    private Task ApproveAsync(Report report, Guid? signalId = null) => WithUnitOfWorkAsync(async () =>
        await Moderation.ApproveAsync(await Reports.GetAsync(report.Id), Moderator, null, null, null, signalId));

    private async Task<Signal> SignalOfAsync(Report report)
    {
        var link = await WithUnitOfWorkAsync(() => Signals.FindActiveLinkAsync(report.Id));
        return await WithUnitOfWorkAsync(() => Signals.GetAsync(link.ShouldNotBeNull().SignalId));
    }

    private Task<Signal> ReloadAsync(Signal signal) => WithUnitOfWorkAsync(() => Signals.GetAsync(signal.Id));

    [Fact]
    public async Task Approving_without_a_signal_publishes_a_new_one()
    {
        var data = await ArrangeAsync();
        var report = await SubmittedAsync(data);

        await ApproveAsync(report);

        var signal = await SignalOfAsync(report);
        var stored = await WithUnitOfWorkAsync(() => Reports.GetAsync(report.Id));
        (signal.IsPublished, signal.ReportCount, signal.ContributorCount, signal.Status, signal.CategoryId)
            .ShouldBe((true, 1, 1, SignalStatus.Emerging, data.Lighting.Id));
        signal.Center.Coordinate.Equals2D(stored.PublicLocation.Coordinate, 1e-9).ShouldBeTrue();
        signal.Title.ShouldBe(report.Title);
    }

    [Fact]
    public async Task Three_contributors_make_a_signal_active()
    {
        var data = await ArrangeAsync();
        var owner = Guid.NewGuid();
        var first = await SubmittedAsync(data, owner);
        await ApproveAsync(first);
        var signal = await SignalOfAsync(first);

        await ApproveAsync(await SubmittedAsync(data, owner, northMeters: 50), signal.Id);
        (await ReloadAsync(signal)).ShouldSatisfyAllConditions(
            s => s.ReportCount.ShouldBe(2), s => s.ContributorCount.ShouldBe(1), s => s.Status.ShouldBe(SignalStatus.Emerging));

        await ApproveAsync(await SubmittedAsync(data, northMeters: 80), signal.Id);
        await ApproveAsync(await SubmittedAsync(data, northMeters: 120), signal.Id);

        var active = await ReloadAsync(signal);
        (active.ReportCount, active.ContributorCount, active.Status).ShouldBe((4, 3, SignalStatus.Active));
    }

    [Fact]
    public async Task A_report_cannot_join_a_signal_of_another_category()
    {
        var data = await ArrangeAsync();
        var lighting = await SubmittedAsync(data);
        await ApproveAsync(lighting);
        var signal = await SignalOfAsync(lighting);
        var pothole = await SubmittedAsync(data, category: data.Roads);

        var error = await Should.ThrowAsync<BusinessException>(() => ApproveAsync(pothole, signal.Id));

        error.Code.ShouldBe(ExceptionCodes.Signal.CategoryMismatch);
        (await WithUnitOfWorkAsync(() => Reports.GetAsync(pothole.Id))).ModerationStatus.ShouldBe(ModerationStatus.Pending);
    }

    [Fact]
    public async Task Moving_a_report_recounts_both_signals()
    {
        var data = await ArrangeAsync();
        var first = await SubmittedAsync(data);
        await ApproveAsync(first);
        var from = await SignalOfAsync(first);
        var second = await SubmittedAsync(data, northMeters: 50);
        await ApproveAsync(second, from.Id);
        var other = await SubmittedAsync(data, northMeters: 900);
        await ApproveAsync(other);
        var to = await SignalOfAsync(other);

        await WithUnitOfWorkAsync(async () => await Moderation.MoveAsync(await Reports.GetAsync(second.Id), Moderator, to.Id));

        (await ReloadAsync(from)).ReportCount.ShouldBe(1);
        (await ReloadAsync(to)).ReportCount.ShouldBe(2);
        (await SignalOfAsync(second)).Id.ShouldBe(to.Id);
    }

    [Fact]
    public async Task Unpublishing_the_last_report_takes_the_signal_off()
    {
        var data = await ArrangeAsync();
        var report = await SubmittedAsync(data);
        await ApproveAsync(report);
        var signal = await SignalOfAsync(report);

        await WithUnitOfWorkAsync(async () =>
            await Moderation.UnpublishAsync(await Reports.GetAsync(report.Id), Moderator, ModerationReason.PersonalData, null));

        (await ReloadAsync(signal)).IsPublished.ShouldBeFalse();
        (await WithUnitOfWorkAsync(() => Signals.FindActiveLinkAsync(report.Id))).ShouldBeNull();
        var query = new SignalQuery(BoxAround(data.City), null, null, null, null);
        (await WithUnitOfWorkAsync(() => Signals.GetPublishedListAsync(query, 0, 10))).ShouldNotContain(s => s.Id == signal.Id);
    }

    [Fact]
    public async Task Withdrawing_an_approved_report_unlinks_it()
    {
        var data = await ArrangeAsync();
        var report = await SubmittedAsync(data);
        await ApproveAsync(report);
        var signal = await SignalOfAsync(report);

        await WithUnitOfWorkAsync(async () => await ReportManager.WithdrawAsync(await Reports.GetAsync(report.Id)));

        (await WithUnitOfWorkAsync(() => Signals.FindActiveLinkAsync(report.Id))).ShouldBeNull();
        (await ReloadAsync(signal)).ShouldSatisfyAllConditions(s => s.IsPublished.ShouldBeFalse(), s => s.ReportCount.ShouldBe(0));
    }

    [Fact]
    public async Task Candidates_are_near_recent_and_of_the_same_category()
    {
        var data = await ArrangeAsync();
        var near = await SubmittedAsync(data, northMeters: 100);
        var nearest = await SubmittedAsync(data, northMeters: 40);
        var far = await SubmittedAsync(data, northMeters: 1000);
        var otherCategory = await SubmittedAsync(data, northMeters: 20, category: data.Roads);
        var old = await SubmittedAsync(data, northMeters: 30, observedDaysAgo: 30);
        foreach (var report in new[] { near, nearest, far, otherCategory, old })
        {
            await ApproveAsync(report);
        }

        var origin = new Point(data.City.Longitude, data.City.Latitude) { SRID = AreaConstants.Srid };
        var candidates = await WithUnitOfWorkAsync(() =>
            Signals.GetCandidatesAsync(data.Lighting.Id, origin, 300, DateTime.UtcNow.AddDays(-14), 10));

        // Centres sit on the public grid, so "nearest" is measured from them, not from the exact points.
        var expected = new[] { await SignalOfAsync(nearest), await SignalOfAsync(near) };
        candidates.Select(c => c.Signal.Id).ShouldBe(expected.Select(s => s.Id), ignoreOrder: true);
        candidates.Select(c => c.DistanceMeters).ShouldBeInOrder();
        candidates.ShouldAllBe(c => c.DistanceMeters <= 300);
    }

    [Fact]
    public async Task The_map_query_keeps_to_its_box_and_filters()
    {
        var data = await ArrangeAsync();
        var lighting = await SubmittedAsync(data);
        var pothole = await SubmittedAsync(data, northMeters: 500, category: data.Roads);
        var elsewhere = await ArrangeAsync();
        var outside = await SubmittedAsync(elsewhere);
        foreach (var report in new[] { lighting, pothole, outside })
        {
            await ApproveAsync(report);
        }

        var box = BoxAround(data.City);
        var inBox = await WithUnitOfWorkAsync(() => Signals.GetPublishedListAsync(new SignalQuery(box, null, null, null, null), 0, 10));
        var lightingOnly = await WithUnitOfWorkAsync(() => Signals.CountPublishedAsync(new SignalQuery(box, data.Lighting.Id, null, null, null)));
        var activeOnly = await WithUnitOfWorkAsync(() => Signals.CountPublishedAsync(new SignalQuery(box, null, [SignalStatus.Active], null, null)));
        var future = await WithUnitOfWorkAsync(() => Signals.CountPublishedAsync(new SignalQuery(box, null, null, DateTime.UtcNow.AddDays(1), null)));

        inBox.Select(s => s.Id).ShouldBe(new[] { (await SignalOfAsync(lighting)).Id, (await SignalOfAsync(pothole)).Id }, ignoreOrder: true);
        (lightingOnly, activeOnly, future).ShouldBe((1L, 0L, 0L));
    }

    private static Envelope BoxAround(AreaTestData area) =>
        new(area.Longitude - 0.05, area.Longitude + 0.05, area.Latitude - 0.05, area.Latitude + 0.05);
}
