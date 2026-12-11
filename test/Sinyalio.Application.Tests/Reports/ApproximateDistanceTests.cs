using Shouldly;
using Sinyalio.Services.Reports;
using Xunit;

namespace Sinyalio.Reports;

public class ApproximateDistanceTests
{
    [Theory]
    [InlineData(0, 50)]
    [InlineData(24, 50)]
    [InlineData(74, 50)]
    [InlineData(76, 100)]
    [InlineData(1234, 1250)]
    public void Distances_are_shown_in_50_meter_steps_starting_at_50(double meters, double shown)
    {
        ApproximateDistance.Of(meters).ShouldBe(shown);
    }
}
