using Shouldly;
using Xunit;

namespace Sinyalio.Platform;

public class MedianTests
{
    [Fact]
    public void The_median_of_an_odd_count_is_the_middle_value()
    {
        Statistics.Median([9, 1, 5]).ShouldBe(5);
    }

    [Fact]
    public void The_median_of_an_even_count_is_the_mean_of_the_two_middle_values()
    {
        Statistics.Median([4, 1, 3, 2]).ShouldBe(2.5);
    }

    [Fact]
    public void There_is_no_median_of_nothing()
    {
        Statistics.Median([]).ShouldBeNull();
    }
}
