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
        var exception = Should.Throw<BusinessException>(() => new Category(Guid.NewGuid(), slug, null, "bus", 1, false));

        exception.Code.ShouldBe(ExceptionCodes.Category.InvalidSlug);
    }

    [Fact]
    public void A_new_category_is_active_and_can_be_deactivated()
    {
        var category = new Category(Guid.NewGuid(), "street-light", null, "lamp", 1, false);
        category.IsActive.ShouldBeTrue();

        category.Deactivate();

        category.IsActive.ShouldBeFalse();
    }
}
