using System;
using System.Threading.Tasks;
using Shouldly;
using Sinyalio.Areas;
using Sinyalio.Constants;
using Sinyalio.Dtos.Me;
using Sinyalio.Repositories.Areas;
using Sinyalio.Security;
using Sinyalio.Services.Me;
using Volo.Abp;
using Xunit;

namespace Sinyalio.Me;

/// <summary>A person keeps the city they live in on their account; the app opens on it.</summary>
public class UserProfileTests : SinyalioIntegrationTestBase
{
    public UserProfileTests(PostgisFixture database) : base(database)
    {
    }

    private IMyProfileAppService Profile => GetRequiredService<IMyProfileAppService>();

    private static TestUser NewPerson() => new(Guid.NewGuid(), $"kisi{Guid.NewGuid():N}", "Ayşe", "Yılmaz");

    private async Task<AreaTestData> CityAsync()
    {
        var city = new AreaTestData();
        var areas = GetRequiredService<IAreaRepository>();
        await WithUnitOfWorkAsync(() => city.InsertAsync(a => areas.InsertAsync(a, autoSave: true)));
        return city;
    }

    [Fact]
    public async Task A_person_sets_and_clears_their_city()
    {
        var city = await CityAsync();
        var person = NewPerson();

        (await AsUserAsync(person, () => Profile.GetAsync())).CityId.ShouldBeNull();
        await AsUserAsync(person, () => Profile.UpdateAsync(new UpdateMyProfileDto { CityId = city.City.Id }));
        var set = await AsUserAsync(person, () => Profile.GetAsync());
        (set.CityId, set.CityName).ShouldBe(((Guid?)city.City.Id, city.City.Name));

        await AsUserAsync(person, () => Profile.UpdateAsync(new UpdateMyProfileDto { CityId = null }));
        var cleared = await AsUserAsync(person, () => Profile.GetAsync());
        (cleared.CityId, cleared.CityName).ShouldBe(((Guid?)null, (string?)null));
    }

    [Fact]
    public async Task A_district_is_not_accepted_as_a_city()
    {
        var city = await CityAsync();

        var error = await Should.ThrowAsync<BusinessException>(() =>
            AsUserAsync(NewPerson(), () => Profile.UpdateAsync(new UpdateMyProfileDto { CityId = city.District.Id })));

        error.Code.ShouldBe(ExceptionCodes.Profile.NotACity);
    }
}
