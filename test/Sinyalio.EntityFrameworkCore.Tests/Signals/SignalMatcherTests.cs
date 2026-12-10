using System;
using System.Linq;
using System.Threading.Tasks;
using NetTopologySuite.Geometries;
using Shouldly;
using Sinyalio.Constants;
using Sinyalio.Entities.Categories;
using Sinyalio.Managers.Signals.Matching;
using Volo.Abp.Domain.Repositories;
using Xunit;

namespace Sinyalio.Signals;

public class SignalMatcherTests : SignalIntegrationTestBase
{
    public SignalMatcherTests(PostgisFixture database) : base(database)
    {
    }

    private SignalMatcher Matcher => GetRequiredService<SignalMatcher>();

    private async Task<Guid> PublishedSignalAsync(Arranged data, double northMeters, string title)
    {
        var report = await SubmittedAsync(data, northMeters: northMeters, title: title);
        await ApproveAsync(report);
        return (await SignalOfAsync(report)).Id;
    }

    private static readonly GeometryFactory Geometry = new(new PrecisionModel(), AreaConstants.Srid);

    private static MatchQuery QueryAt(Arranged data, string title, Guid? subCategoryId = null) =>
        new(data.Lighting.Id, subCategoryId, Geometry.CreatePoint(new Coordinate(data.City.Longitude, data.City.Latitude)), title);

    [Fact]
    public async Task A_closer_signal_with_the_same_title_ranks_first()
    {
        var data = await ArrangeAsync();
        await PublishedSignalAsync(data, 50, "Kaldırım çökmüş");
        var sameTitle = await PublishedSignalAsync(data, 150, "Sokak lambası yanmıyor");

        var matches = await WithUnitOfWorkAsync(() => Matcher.FindAsync(QueryAt(data, "Sokak lambası yanmıyor"), 10));

        matches.Count.ShouldBe(2);
        matches[0].Signal.Id.ShouldBe(sameTitle);
        matches[0].TextSimilarity.ShouldBe(1);
        matches[0].Score.ShouldBeGreaterThan(matches[1].Score);
    }

    [Fact]
    public async Task A_category_radius_override_narrows_the_candidates()
    {
        var data = await ArrangeAsync();
        await PublishedSignalAsync(data, 200, "Sokak lambası yanmıyor");
        await SetLightingRangeAsync(data, 100);
        try
        {
            var matches = await WithUnitOfWorkAsync(() => Matcher.FindAsync(QueryAt(data, "Sokak lambası yanmıyor"), 10));

            matches.ShouldBeEmpty();
        }
        finally
        {
            // The seeded categories are shared by every test of the run.
            await SetLightingRangeAsync(data, null);
        }
    }

    private Task SetLightingRangeAsync(Arranged data, double? radiusMeters) => WithUnitOfWorkAsync(async () =>
    {
        var categories = GetRequiredService<IRepository<Category, Guid>>();
        var lighting = await categories.GetAsync(data.Lighting.Id);
        lighting.SetMatching(radiusMeters, null);
        await categories.UpdateAsync(lighting);
    });

    [Fact]
    public async Task A_subcategory_s_own_range_applies_to_its_reports()
    {
        var data = await ArrangeAsync();
        // Signal centres snap to a ~150 m grid (up to 75 m per axis): 260 m stays beyond the 150 m range wherever it lands.
        await PublishedSignalAsync(data, 260, "Sokak lambası yanmıyor");
        var streetLight = await WithUnitOfWorkAsync(async () =>
            (await GetRequiredService<IRepository<Category, Guid>>().GetListAsync()).Single(c => c.Slug == "street-light"));

        var matches = await WithUnitOfWorkAsync(() => Matcher.FindAsync(QueryAt(data, "Sokak lambası yanmıyor", streetLight.Id), 10));

        streetLight.MatchRadiusMeters.ShouldBe(150);
        matches.ShouldBeEmpty();
    }

    [Fact]
    public async Task A_report_with_a_one_word_title_still_gets_nearby_signals()
    {
        var data = await ArrangeAsync();
        var nearby = await PublishedSignalAsync(data, 30, "Sokak lambası yanmıyor");

        var matches = await WithUnitOfWorkAsync(() => Matcher.FindAsync(QueryAt(data, "Su"), 10));

        matches.Single().Signal.Id.ShouldBe(nearby);
        matches.Single().TextSimilarity.ShouldBeLessThan(0.2);
    }
}
