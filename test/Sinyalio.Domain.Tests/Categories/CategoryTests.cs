using System;
using Shouldly;
using Sinyalio.Constants;
using Sinyalio.Entities.Categories;
using Volo.Abp;
using Xunit;

namespace Sinyalio.Categories;

public class CategoryTests
{
    [Theory]
    [InlineData("Ulaşım")]
    [InlineData("street light")]
    [InlineData("-lighting")]
    [InlineData("")]
    public void Slug_must_be_lower_kebab_case(string slug)
    {
        var exception = Should.Throw<BusinessException>(() => new Category(Guid.NewGuid(), slug, null, "bus", 1, false, "Ulaşım", null));

        exception.Code.ShouldBe(ExceptionCodes.Category.InvalidSlug);
    }

    [Fact]
    public void A_new_category_is_active_and_can_be_deactivated()
    {
        var category = new Category(Guid.NewGuid(), "street-light", null, "lamp", 1, false, "Sokak lambası", null);
        category.IsActive.ShouldBeTrue();

        category.Deactivate();

        category.IsActive.ShouldBeFalse();
    }

    [Fact]
    public void A_category_without_an_english_name_shows_its_turkish_one()
    {
        var named = new Category(Guid.NewGuid(), "street-light", null, "lamp", 1, false, "Sokak lambası", "Street light");
        var turkishOnly = new Category(Guid.NewGuid(), "park-light", null, "lamp", 1, false, "Park lambası", " ");

        (named.NameIn("tr"), named.NameIn("en")).ShouldBe(("Sokak lambası", "Street light"));
        turkishOnly.NameIn("en").ShouldBe("Park lambası");
        turkishOnly.NameEn.ShouldBeNull();
    }

    [Fact]
    public void A_category_needs_a_name()
    {
        Should.Throw<ArgumentException>(() => new Category(Guid.NewGuid(), "street-light", null, "lamp", 1, false, "  ", null));
    }

    [Theory]
    [InlineData("Çöp toplanmaması", "cop-toplanmamasi")]
    [InlineData("  Yol & kaldırım (ana cadde) ", "yol-kaldirim-ana-cadde")]
    [InlineData("İŞIK", "isik")]
    public void A_slug_is_made_from_the_turkish_name(string name, string slug)
    {
        CategorySlug.From(name).ShouldBe(slug);
    }
}
