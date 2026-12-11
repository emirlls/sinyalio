using System.Linq;
using System.Threading.Tasks;
using Shouldly;
using Sinyalio.Dtos.Areas;
using Sinyalio.Enums;
using Sinyalio.Repositories.Areas;
using Sinyalio.Services.Areas;
using Volo.Abp.Validation;
using Xunit;

namespace Sinyalio.Areas;

public class AreaAppServiceTests : SinyalioIntegrationTestBase
{
    public AreaAppServiceTests(PostgisFixture database) : base(database)
    {
    }

    private IAreaAppService Service => GetRequiredService<IAreaAppService>();

    private async Task<AreaTestData> CreateCityAsync()
    {
        var data = new AreaTestData();
        var areas = GetRequiredService<IAreaRepository>();
        await WithUnitOfWorkAsync(() => data.InsertAsync(area => areas.InsertAsync(area, autoSave: true)));
        return data;
    }

    [Fact]
    public async Task Search_matches_whatever_the_case_and_turkish_letters_typed()
    {
        var data = await CreateCityAsync();

        var result = await Service.SearchAsync(new AreaSearchInput { Filter = $"  KADIKÖY{data.Token.ToUpperInvariant()} " });

        var district = result.Items.ShouldHaveSingleItem();
        district.Id.ShouldBe(data.District.Id);
        district.ParentId.ShouldBe(data.City.Id);
        district.Type.ShouldBe(AreaType.District);
        district.DisplayPath.ShouldBe(data.District.DisplayPath);
        district.Latitude.ShouldBe(data.Latitude);
        district.Longitude.ShouldBe(data.Longitude);
    }

    [Fact]
    public async Task A_found_area_names_its_city_so_a_picker_can_fill_its_lists()
    {
        var data = await CreateCityAsync();

        var found = (await Service.SearchAsync(new AreaSearchInput { Filter = data.Token })).Items;

        found.Single(a => a.Id == data.Neighborhood.Id).CityId.ShouldBe(data.City.Id);
        found.Single(a => a.Id == data.District.Id).CityId.ShouldBe(data.City.Id);
        found.Single(a => a.Id == data.City.Id).CityId.ShouldBe(data.City.Id);
    }

    [Fact]
    public async Task An_area_carries_the_box_its_boundary_spans_so_a_map_can_show_all_of_it()
    {
        var data = await CreateCityAsync();

        var city = (await Service.SearchAsync(new AreaSearchInput { Filter = $"şehir{data.Token}" })).Items.ShouldHaveSingleItem();

        city.Bounds.ShouldNotBeNull();
        city.Bounds.West.ShouldBe(data.Longitude - 0.30, 1e-9);
        city.Bounds.South.ShouldBe(data.Latitude - 0.30, 1e-9);
        city.Bounds.East.ShouldBe(data.Longitude + 0.30, 1e-9);
        city.Bounds.North.ShouldBe(data.Latitude + 0.30, 1e-9);
    }

    [Theory]
    [InlineData("k", 20)]
    [InlineData("kadıköy", 51)]
    [InlineData("kadıköy", 0)]
    public async Task Search_rejects_a_too_short_filter_or_a_result_count_out_of_range(string filter, int maxResultCount)
    {
        await Should.ThrowAsync<AbpValidationException>(() =>
            Service.SearchAsync(new AreaSearchInput { Filter = filter, MaxResultCount = maxResultCount }));
    }

    [Fact]
    public async Task Search_rejects_a_filter_of_only_spaces()
    {
        await Should.ThrowAsync<AbpValidationException>(() => Service.SearchAsync(new AreaSearchInput { Filter = "     " }));
    }

    [Fact]
    public async Task Children_list_one_level_and_hide_inactive_areas()
    {
        var data = await CreateCityAsync();
        var closed = data.Create(AreaType.District, $"Kapalı{data.Token}", data.City, 0.01);
        closed.Deactivate();
        await WithUnitOfWorkAsync(() => GetRequiredService<IAreaRepository>().InsertAsync(closed, autoSave: true));

        var children = await Service.GetListAsync(new AreaListInput { ParentId = data.City.Id });

        children.Items.Select(a => a.Id).ShouldBe([data.District.Id]);
    }

    [Fact]
    public async Task Resolve_names_the_neighbourhood_district_and_city_of_a_point()
    {
        var data = await CreateCityAsync();

        var resolved = await Service.ResolveAsync(new AreaResolveInput { Latitude = data.Latitude, Longitude = data.Longitude });

        resolved.City!.Id.ShouldBe(data.City.Id);
        resolved.District!.Id.ShouldBe(data.District.Id);
        resolved.Neighborhood!.Id.ShouldBe(data.Neighborhood.Id);
    }

    [Fact]
    public async Task Resolve_returns_nothing_for_a_point_outside_every_area()
    {
        var data = await CreateCityAsync();

        var resolved = await Service.ResolveAsync(new AreaResolveInput { Latitude = data.Latitude + 1, Longitude = data.Longitude + 1 });

        // Other tests' made-up cities lie elsewhere; none covers this point.
        (resolved.City?.Name ?? "").ShouldNotContain(data.Token);
        resolved.Neighborhood.ShouldBeNull();
    }

    [Theory]
    [InlineData(91, 30)]
    [InlineData(-91, 30)]
    [InlineData(39, 181)]
    [InlineData(39, -181)]
    public async Task Resolve_rejects_coordinates_off_the_globe(double latitude, double longitude)
    {
        await Should.ThrowAsync<AbpValidationException>(() =>
            Service.ResolveAsync(new AreaResolveInput { Latitude = latitude, Longitude = longitude }));
    }
}
