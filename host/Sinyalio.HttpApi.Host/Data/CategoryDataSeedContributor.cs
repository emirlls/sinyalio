using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Sinyalio.Constants;
using Sinyalio.Entities.Categories;
using Sinyalio.Repositories.Categories;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Guids;
using Volo.Abp.Uow;

namespace Sinyalio.Data;

/// <summary>
/// The starting categories of the pilot (city life and neighbourhood problems, spec §2.3). Only missing slugs are
/// added: a category an administrator changed or deactivated is left as it is on every later start.
/// </summary>
public class CategoryDataSeedContributor : IDataSeedContributor, ITransientDependency
{
    public record SeedCategory(string Slug, string Name, string NameEn, string Icon, bool IsSensitive, params SeedCategory[] Children);

    public static readonly IReadOnlyList<SeedCategory> Categories =
    [
        new("transport", "Ulaşım", "Transport", "bus", false,
            new SeedCategory("public-transport-delay", "Toplu taşıma gecikmesi", "Public transport delays", "clock-alert", false),
            new SeedCategory("bus-stop", "Durak sorunu", "Bus stop problems", "bus-front", false)),
        new("roads", "Yol ve kaldırım", "Roads and pavements", "construction", false,
            new SeedCategory("pothole", "Yolda çukur", "Potholes", "circle-dot", false),
            new SeedCategory("sidewalk", "Kaldırım sorunu", "Pavement problems", "footprints", false)),
        new("lighting", "Aydınlatma", "Lighting", "lamp", false,
            new SeedCategory("street-light", "Sokak lambası arızası", "Broken street lights", "lamp-floor", false)),
        new("internet", "İnternet ve telekomünikasyon", "Internet and telecom", "wifi", false,
            new SeedCategory("internet-outage", "İnternet kesintisi", "Internet outages", "wifi-off", false),
            new SeedCategory("mobile-coverage", "Mobil şebeke kapsaması", "Mobile coverage", "signal", false)),
        new("waste", "Temizlik ve atık", "Cleaning and waste", "trash-2", false,
            new SeedCategory("garbage-collection", "Çöp toplanmaması", "Missed rubbish collection", "truck", false),
            new SeedCategory("littering", "Çevre kirliliği", "Littering", "trash", false)),
        new("accessibility", "Erişilebilirlik", "Accessibility", "accessibility", false,
            new SeedCategory("ramp-elevator", "Rampa ve asansör", "Ramps and lifts", "arrow-up-down", false)),
        new("noise", "Gürültü", "Noise", "volume-2", true,
            new SeedCategory("noise-construction", "İnşaat gürültüsü", "Construction noise", "hammer", true),
            new SeedCategory("noise-venue", "Mekân gürültüsü", "Venue noise", "music", true)),
        new("water", "Su ve altyapı", "Water and infrastructure", "droplets", false,
            new SeedCategory("water-outage", "Su kesintisi", "Water outages", "droplet-off", false),
            new SeedCategory("sewage", "Kanalizasyon ve taşkın", "Sewage and flooding", "waves", false)),
    ];

    /// <summary>
    /// Matching ranges that differ from the platform default (spec §7.1: a street light is matched by its spot, an
    /// outage by its district). Set when a category is created; moderators tune them afterwards.
    /// </summary>
    public static readonly IReadOnlyDictionary<string, (double RadiusMeters, int WindowDays)> MatchingRanges =
        new Dictionary<string, (double, int)>
        {
            ["street-light"] = (150, 14),
            ["pothole"] = (100, 30),
            ["sidewalk"] = (100, 30),
            ["internet-outage"] = (2000, 3),
            ["mobile-coverage"] = (2000, 7),
            ["water-outage"] = (1500, 3),
            ["public-transport-delay"] = (1000, 7),
            ["garbage-collection"] = (300, 7)
        };

    private readonly ICategoryRepository _categoryRepository;
    private readonly IGuidGenerator _guidGenerator;

    public CategoryDataSeedContributor(ICategoryRepository categoryRepository, IGuidGenerator guidGenerator)
    {
        _categoryRepository = categoryRepository;
        _guidGenerator = guidGenerator;
    }

    [UnitOfWork]
    public virtual async Task SeedAsync(DataSeedContext context)
    {
        if (context.TenantId is not null)
        {
            return;
        }

        var existing = (await _categoryRepository.GetListAsync()).ToDictionary(c => c.Slug);
        var sortOrder = 0;
        foreach (var group in Categories)
        {
            var parent = await EnsureAsync(existing, group, null, sortOrder += CategoryConstants.SortOrderStep);
            var childOrder = 0;
            foreach (var child in group.Children)
            {
                await EnsureAsync(existing, child, parent.Id, childOrder += CategoryConstants.SortOrderStep);
            }
        }
    }

    private async Task<Category> EnsureAsync(
        Dictionary<string, Category> existing,
        SeedCategory seed,
        Guid? parentId,
        int sortOrder)
    {
        if (existing.TryGetValue(seed.Slug, out var category))
        {
            return category;
        }

        category = new Category(_guidGenerator.Create(), seed.Slug, parentId, seed.Icon, sortOrder, seed.IsSensitive, seed.Name, seed.NameEn);
        if (MatchingRanges.TryGetValue(seed.Slug, out var range))
        {
            category.SetMatching(range.RadiusMeters, range.WindowDays);
        }

        await _categoryRepository.InsertAsync(category, autoSave: true);
        existing[seed.Slug] = category;
        return category;
    }
}
