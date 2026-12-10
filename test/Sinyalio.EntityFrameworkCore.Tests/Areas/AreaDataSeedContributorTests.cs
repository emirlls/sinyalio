using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Shouldly;
using Sinyalio.Data.Areas;
using Sinyalio.Enums;
using Sinyalio.Repositories.Areas;
using Volo.Abp.Data;
using Xunit;

namespace Sinyalio.Areas;

public class AreaDataSeedContributorTests : SinyalioIntegrationTestBase
{
    public AreaDataSeedContributorTests(PostgisFixture database) : base(database)
    {
    }

    private IAreaRepository Areas => GetRequiredService<IAreaRepository>();

    /// <summary>A seed file with a made-up city, district and neighbourhood, listed children first on purpose.</summary>
    private static (string Path, AreaTestData Data) WriteSeedFile()
    {
        var data = new AreaTestData();
        var path = Path.Combine(Path.GetTempPath(), $"areas-{data.Token}.geojson.gz");
        using (var file = File.Create(path))
        {
            AreaSeedFile.Write(file, [
                Record(data.Neighborhood, data.Token + "-d"),
                Record(data.District, data.Token + "-c"),
                Record(data.City, null)
            ]);
        }

        return (path, data);

        AreaSeedRecord Record(Entities.Areas.Area area, string? parentCode) => new(
            CodeOf(data, area.Type), area.Type, area.Name, parentCode, area.DisplayPath, area.Boundary!, area.Center!);
    }

    private static string CodeOf(AreaTestData data, AreaType type) => type switch
    {
        AreaType.City => data.Token + "-c",
        AreaType.District => data.Token + "-d",
        _ => data.Token + "-n"
    };

    private Task SeedAsync(string path)
    {
        var contributor = ActivatorUtilities.CreateInstance<AreaDataSeedContributor>(
            ServiceProvider, Options.Create(new AreaSeedOptions { FilePath = path }));
        return contributor.SeedAsync(new DataSeedContext());
    }

    [Fact]
    public async Task The_file_keeps_every_field()
    {
        var (path, data) = WriteSeedFile();

        await using var file = File.OpenRead(path);
        var district = AreaSeedFile.Read(file).Single(r => r.Type == AreaType.District);

        district.Name.ShouldBe(data.District.Name);
        district.ParentCode.ShouldBe(data.Token + "-c");
        district.DisplayPath.ShouldBe(data.District.DisplayPath);
        district.Boundary.EqualsTopologically(data.District.Boundary!).ShouldBeTrue();
        district.Center.Coordinate.Equals2D(data.District.Center!.Coordinate, 1e-9).ShouldBeTrue();
    }

    [Fact]
    public async Task Seeding_adds_the_areas_under_their_parents()
    {
        var (path, data) = WriteSeedFile();

        await SeedAsync(path);

        var areas = await WithUnitOfWorkAsync(() => Areas.GetListAsync(a => a.ExternalCode.StartsWith(data.Token)));
        var city = areas.Single(a => a.Type == AreaType.City);
        var district = areas.Single(a => a.Type == AreaType.District);
        var neighborhood = areas.Single(a => a.Type == AreaType.Neighborhood);
        city.ParentId.ShouldBeNull();
        district.ParentId.ShouldBe(city.Id);
        neighborhood.ParentId.ShouldBe(district.Id);
    }

    [Fact]
    public async Task Seeding_twice_adds_nothing_new_and_keeps_a_deactivated_area_inactive()
    {
        var (path, data) = WriteSeedFile();
        await SeedAsync(path);
        await WithUnitOfWorkAsync(async () =>
        {
            var district = await Areas.GetAsync(a => a.ExternalCode == data.Token + "-d");
            district.Deactivate();
            await Areas.UpdateAsync(district);
        });

        await SeedAsync(path);

        var areas = await WithUnitOfWorkAsync(() => Areas.GetListAsync(a => a.ExternalCode.StartsWith(data.Token)));
        areas.Count.ShouldBe(3);
        areas.Single(a => a.Type == AreaType.District).IsActive.ShouldBeFalse();
    }

    [Fact]
    public async Task A_missing_file_is_skipped()
    {
        await Should.NotThrowAsync(() => SeedAsync(Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.geojson.gz")));
    }
}
