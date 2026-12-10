using System;
using System.Linq;
using System.Threading.Tasks;
using Shouldly;
using Sinyalio.Entities.Areas;
using Sinyalio.Enums;
using Sinyalio.Repositories.Areas;
using Xunit;

namespace Sinyalio.Areas;

public class AreaRepositoryTests : SinyalioIntegrationTestBase
{
    public AreaRepositoryTests(PostgisFixture database) : base(database)
    {
    }

    private IAreaRepository Areas => GetRequiredService<IAreaRepository>();

    private async Task<AreaTestData> CreateCityAsync()
    {
        var data = new AreaTestData();
        await WithUnitOfWorkAsync(() => data.InsertAsync(area => Areas.InsertAsync(area, autoSave: true)));
        return data;
    }

    [Fact]
    public async Task Search_ignores_turkish_letters_and_case()
    {
        var data = await CreateCityAsync();

        var found = await WithUnitOfWorkAsync(() => Areas.SearchAsync(AreaNameNormalizer.Normalize($"KADIKOY{data.Token}"), null, 10));

        found.Select(a => a.Id).ShouldBe([data.District.Id]);
    }

    [Fact]
    public async Task Search_lists_prefix_matches_before_matches_inside_the_name()
    {
        var data = await CreateCityAsync();
        var inner = data.Create(AreaType.Neighborhood, $"Yeni Moda{data.Token}", data.District, 0.01);
        await WithUnitOfWorkAsync(() => Areas.InsertAsync(inner, autoSave: true));

        var found = await WithUnitOfWorkAsync(() => Areas.SearchAsync($"moda{data.Token}", null, 10));

        found.Select(a => a.Id).ShouldBe([data.Neighborhood.Id, inner.Id]);
    }

    [Fact]
    public async Task Search_filters_by_type_and_skips_inactive_areas()
    {
        var data = await CreateCityAsync();
        var closed = data.Create(AreaType.District, $"Kapalı{data.Token}", data.City, 0.01);
        closed.Deactivate();
        await WithUnitOfWorkAsync(() => Areas.InsertAsync(closed, autoSave: true));

        (await WithUnitOfWorkAsync(() => Areas.SearchAsync(data.Token, AreaType.Neighborhood, 10)))
            .Select(a => a.Id).ShouldBe([data.Neighborhood.Id]);
        (await WithUnitOfWorkAsync(() => Areas.SearchAsync($"kapali{data.Token}", null, 10))).ShouldBeEmpty();
    }

    [Fact]
    public async Task Children_are_the_active_areas_one_level_below_by_name()
    {
        var data = await CreateCityAsync();
        var second = data.Create(AreaType.District, $"Beşiktaş{data.Token}", data.City, 0.01);
        await WithUnitOfWorkAsync(() => Areas.InsertAsync(second, autoSave: true));

        var children = await WithUnitOfWorkAsync(() => Areas.GetChildrenAsync(data.City.Id));

        children.Select(a => a.Id).ShouldBe([second.Id, data.District.Id]);
    }

    [Fact]
    public async Task Containing_areas_run_from_the_neighbourhood_up_to_the_city()
    {
        var data = await CreateCityAsync();

        data.Own(await WithUnitOfWorkAsync(() => Areas.GetContainingAsync(data.Inside)))
            .ShouldBe([data.Neighborhood.Id, data.District.Id, data.City.Id]);
        data.Own(await WithUnitOfWorkAsync(() => Areas.GetContainingAsync(data.InCityOnly)))
            .ShouldBe([data.City.Id]);
    }

    [Fact]
    public async Task A_point_outside_every_area_has_no_containing_area()
    {
        var data = await CreateCityAsync();

        data.Own(await WithUnitOfWorkAsync(() => Areas.GetContainingAsync(data.Outside))).ShouldBeEmpty();
    }
}
