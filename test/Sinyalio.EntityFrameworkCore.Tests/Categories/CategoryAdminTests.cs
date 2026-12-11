using System;
using System.Linq;
using System.Threading.Tasks;
using Shouldly;
using Sinyalio.Constants;
using Sinyalio.Data;
using Sinyalio.Dtos.Categories;
using Sinyalio.Services.Categories;
using Volo.Abp;
using Volo.Abp.Data;
using Volo.Abp.Localization;
using Xunit;

namespace Sinyalio.Categories;

/// <summary>Administrators keep the category list: add, rename, hide (never delete: reports point at them).</summary>
public class CategoryAdminTests : SinyalioIntegrationTestBase
{
    public CategoryAdminTests(PostgisFixture database) : base(database)
    {
    }

    private ICategoryAdminAppService Admin => GetRequiredService<ICategoryAdminAppService>();
    private ICategoryAppService Public => GetRequiredService<ICategoryAppService>();

    private async Task<CategoryAdminDto> LightingAsync()
    {
        await GetRequiredService<CategoryDataSeedContributor>().SeedAsync(new DataSeedContext());
        return (await Admin.GetListAsync()).Items.Single(c => c.Slug == "lighting");
    }

    private static CreateCategoryDto Sub(Guid parentId, string name) => new()
    {
        ParentId = parentId, Name = name, NameEn = "Park lighting", Icon = "lamp", IsSensitive = false
    };

    [Fact]
    public async Task An_added_subcategory_can_be_picked_in_both_languages()
    {
        var lighting = await LightingAsync();
        var name = $"Park aydınlatması {Guid.NewGuid():N}"[..30];

        var added = await Admin.CreateAsync(Sub(lighting.Id, name));

        added.Slug.ShouldStartWith("park-aydinlatmasi");
        using (CultureHelper.Use("tr"))
        {
            (await Public.GetListAsync()).Items.Single(c => c.Id == added.Id).DisplayName.ShouldBe(name);
        }

        using (CultureHelper.Use("en"))
        {
            (await Public.GetListAsync()).Items.Single(c => c.Id == added.Id).DisplayName.ShouldBe("Park lighting");
        }
    }

    [Fact]
    public async Task Two_categories_with_the_same_name_get_their_own_slugs()
    {
        var lighting = await LightingAsync();
        var name = $"Tünel lambası {Guid.NewGuid():N}"[..25];

        var first = await Admin.CreateAsync(Sub(lighting.Id, name));
        var second = await Admin.CreateAsync(Sub(lighting.Id, name));

        second.Slug.ShouldNotBe(first.Slug);
        second.SortOrder.ShouldBeGreaterThan(first.SortOrder);
    }

    [Fact]
    public async Task A_subcategory_cannot_hold_subcategories()
    {
        var lighting = await LightingAsync();
        var child = await Admin.CreateAsync(Sub(lighting.Id, $"Alt {Guid.NewGuid():N}"[..20]));

        var error = await Should.ThrowAsync<BusinessException>(() => Admin.CreateAsync(Sub(child.Id, "Torun kategori")));

        error.Code.ShouldBe(ExceptionCodes.Category.InvalidParent);
    }

    [Fact]
    public async Task A_renamed_category_keeps_its_slug()
    {
        var lighting = await LightingAsync();
        var added = await Admin.CreateAsync(Sub(lighting.Id, $"Eski ad {Guid.NewGuid():N}"[..20]));

        var renamed = await Admin.UpdateAsync(added.Id, new UpdateCategoryDto
        {
            Name = "Yeni ad", NameEn = null, Icon = "lamp-floor", IsSensitive = true, SortOrder = 5
        });

        (renamed.Slug, renamed.Name, renamed.NameEn, renamed.Icon, renamed.IsSensitive, renamed.SortOrder)
            .ShouldBe((added.Slug, "Yeni ad", (string?)null, "lamp-floor", true, 5));
    }

    [Fact]
    public async Task A_hidden_category_leaves_the_public_list_but_stays_in_the_admin_list()
    {
        var lighting = await LightingAsync();
        var added = await Admin.CreateAsync(Sub(lighting.Id, $"Gizlenecek {Guid.NewGuid():N}"[..22]));

        await Admin.SetActiveAsync(added.Id, new SetCategoryActiveDto { IsActive = false });

        (await Public.GetListAsync()).Items.ShouldNotContain(c => c.Id == added.Id);
        (await Admin.GetListAsync()).Items.Single(c => c.Id == added.Id).IsActive.ShouldBeFalse();
    }
}
