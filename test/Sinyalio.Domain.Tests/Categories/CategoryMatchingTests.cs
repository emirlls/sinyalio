using System;
using Shouldly;
using Sinyalio.Constants;
using Sinyalio.Entities.Categories;
using Volo.Abp;
using Xunit;

namespace Sinyalio.Categories;

public class CategoryMatchingTests
{
    private static Category New() => new(Guid.NewGuid(), "street-light", null, "lamp", 0, false, "Sokak lambası", null);

    [Fact]
    public void Matching_can_be_overridden_and_cleared()
    {
        var category = New();

        category.SetMatching(150, 7);
        (category.MatchRadiusMeters, category.MatchWindowDays).ShouldBe((150d, 7));

        category.SetMatching(null, null);
        (category.MatchRadiusMeters, category.MatchWindowDays).ShouldBe(((double?)null, (int?)null));
    }

    [Theory]
    [InlineData(24)]
    [InlineData(5001)]
    public void A_radius_outside_25_to_5000_meters_is_refused(double radius) =>
        Should.Throw<BusinessException>(() => New().SetMatching(radius, null)).Code.ShouldBe(ExceptionCodes.Category.InvalidMatching);

    [Theory]
    [InlineData(0)]
    [InlineData(91)]
    public void A_window_outside_1_to_90_days_is_refused(int days) =>
        Should.Throw<BusinessException>(() => New().SetMatching(null, days)).Code.ShouldBe(ExceptionCodes.Category.InvalidMatching);
}
