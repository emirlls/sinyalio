using System.Linq;
using System.Threading.Tasks;
using Shouldly;
using Sinyalio.Dtos.Categories;
using Sinyalio.Security;
using Sinyalio.Services.Categories;
using Sinyalio.Signals;
using Volo.Abp.Validation;
using Xunit;

namespace Sinyalio.Categories;

public class CategoryMatchingAppServiceTests : SignalIntegrationTestBase
{
    public CategoryMatchingAppServiceTests(PostgisFixture database) : base(database)
    {
    }

    private ICategoryMatchingAppService Matching => GetRequiredService<ICategoryMatchingAppService>();

    [Fact]
    public async Task A_moderator_sets_and_clears_a_category_s_matching_range()
    {
        var data = await ArrangeAsync();
        var roads = data.Roads.Id;

        var set = await AsUserAsync(TestUsers.Moderator, () =>
            Matching.UpdateAsync(roads, new UpdateCategoryMatchingDto { RadiusMeters = 120, WindowDays = 21 }));
        (set.RadiusMeters, set.WindowDays, set.HasOverride).ShouldBe((120d, 21, true));

        var cleared = await AsUserAsync(TestUsers.Moderator, () => Matching.UpdateAsync(roads, new UpdateCategoryMatchingDto()));
        (cleared.RadiusMeters, cleared.WindowDays, cleared.HasOverride).ShouldBe((300d, 14, false));

        var list = await AsUserAsync(TestUsers.Moderator, () => Matching.GetListAsync());
        list.Items.Single(c => c.Slug == "street-light").RadiusMeters.ShouldBe(150);
    }

    [Fact]
    public async Task A_radius_of_10_meters_is_refused()
    {
        var data = await ArrangeAsync();

        await Should.ThrowAsync<AbpValidationException>(() => AsUserAsync(TestUsers.Moderator, () =>
            Matching.UpdateAsync(data.Roads.Id, new UpdateCategoryMatchingDto { RadiusMeters = 10 })));
    }
}
