using System.Threading.Tasks;
using Shouldly;
using Sinyalio.Areas;
using Sinyalio.Dtos.Signals;
using Sinyalio.Services.Signals;
using Xunit;

namespace Sinyalio.Signals;

/// <summary>"Find your area" lists the signals of an area and of everything inside it.</summary>
public class SignalListByAreaTests : SignalIntegrationTestBase
{
    public SignalListByAreaTests(PostgisFixture database) : base(database)
    {
    }

    private ISignalAppService SignalService => GetRequiredService<ISignalAppService>();

    [Fact]
    public async Task Listing_by_district_includes_its_neighbourhoods()
    {
        var data = await ArrangeAsync();
        var report = await SubmittedAsync(data);
        await ApproveAsync(report);
        var signal = await SignalOfAsync(report);
        var elsewhere = new AreaTestData();

        var byDistrict = await SignalService.GetListAsync(new SignalListInput { AreaId = data.City.District.Id });
        var byOtherCity = await SignalService.GetListAsync(new SignalListInput { AreaId = elsewhere.City.Id });

        byDistrict.Items.ShouldHaveSingleItem().Id.ShouldBe(signal.Id);
        byOtherCity.TotalCount.ShouldBe(0);
    }
}
