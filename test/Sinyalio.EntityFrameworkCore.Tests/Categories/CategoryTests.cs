using System;
using System.Linq;
using System.Threading.Tasks;
using Shouldly;
using Sinyalio.Data;
using Sinyalio.Entities.Categories;
using Sinyalio.Services.Categories;
using Volo.Abp.Data;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Localization;
using Xunit;

namespace Sinyalio.Categories;

public class CategoryTests : SinyalioIntegrationTestBase
{
    public CategoryTests(PostgisFixture database) : base(database)
    {
    }

    private Task SeedAsync() => GetRequiredService<CategoryDataSeedContributor>().SeedAsync(new DataSeedContext());

    private IRepository<Category, Guid> Categories => GetRequiredService<IRepository<Category, Guid>>();

    [Fact]
    public async Task Seeding_twice_keeps_one_row_per_slug()
    {
        await SeedAsync();
        await SeedAsync();

        var slugs = await WithUnitOfWorkAsync(async () => (await Categories.GetListAsync()).Select(c => c.Slug).ToList());

        slugs.ShouldBeUnique();
        slugs.ShouldContain("transport");
        slugs.ShouldContain("street-light");
    }

    [Fact]
    public async Task Seeding_does_not_reactivate_a_deactivated_category()
    {
        await SeedAsync();
        await WithUnitOfWorkAsync(async () =>
        {
            var noise = await Categories.GetAsync(c => c.Slug == "noise-construction");
            noise.Deactivate();
            await Categories.UpdateAsync(noise);
        });

        await SeedAsync();

        var reseeded = await WithUnitOfWorkAsync(() => Categories.GetAsync(c => c.Slug == "noise-construction"));
        reseeded.IsActive.ShouldBeFalse();
        await WithUnitOfWorkAsync(async () =>
        {
            reseeded.Activate();
            await Categories.UpdateAsync(reseeded);
        });
    }

    [Fact]
    public async Task List_returns_only_active_categories_in_sort_order()
    {
        await SeedAsync();
        var hidden = new Category(Guid.NewGuid(), $"hidden-{Guid.NewGuid():N}"[..20], null, "eye-off", 0, false, "Gizli", null);
        hidden.Deactivate();
        await WithUnitOfWorkAsync(() => Categories.InsertAsync(hidden));

        var list = (await GetRequiredService<ICategoryAppService>().GetListAsync()).Items;

        list.ShouldNotContain(c => c.Id == hidden.Id);
        var topLevel = list.Where(c => c.ParentId == null).Select(c => c.SortOrder).ToList();
        topLevel.ShouldBe(topLevel.OrderBy(x => x).ToList());
        list.ShouldAllBe(c => c.ParentId == null || list.Any(p => p.Id == c.ParentId));
    }

    [Fact]
    public async Task List_names_categories_in_the_request_language()
    {
        await SeedAsync();
        var service = GetRequiredService<ICategoryAppService>();

        using (CultureHelper.Use("tr"))
        {
            (await service.GetListAsync()).Items.Single(c => c.Slug == "transport").DisplayName.ShouldBe("Ulaşım");
        }

        using (CultureHelper.Use("en"))
        {
            (await service.GetListAsync()).Items.Single(c => c.Slug == "transport").DisplayName.ShouldBe("Transport");
        }
    }

    [Fact]
    public async Task Sensitive_categories_are_flagged()
    {
        await SeedAsync();

        var list = (await GetRequiredService<ICategoryAppService>().GetListAsync()).Items;

        list.Single(c => c.Slug == "noise").IsSensitive.ShouldBeTrue();
        list.Single(c => c.Slug == "lighting").IsSensitive.ShouldBeFalse();
    }
}
