using System;
using System.Linq;
using System.Threading.Tasks;
using NetTopologySuite.Geometries;
using Shouldly;
using Sinyalio.Areas;
using Sinyalio.Constants;
using Sinyalio.Data;
using Sinyalio.Entities.Categories;
using Sinyalio.Entities.Reports;
using Sinyalio.Entities.Signals;
using Sinyalio.Enums;
using Sinyalio.Managers.Moderation;
using Sinyalio.Managers.Reports;
using Sinyalio.Repositories.Areas;
using Sinyalio.Repositories.Reports;
using Sinyalio.Repositories.Signals;
using Volo.Abp;
using Volo.Abp.Data;
using Volo.Abp.Domain.Repositories;
using Xunit;

namespace Sinyalio.Signals;

/// <summary>Arranges a city, the seeded categories and reports moderated into signals.</summary>
public abstract class SignalIntegrationTestBase : SinyalioIntegrationTestBase
{
    protected const double DegreesPer100Meters = 0.0009;
    protected static readonly Guid Moderator = Guid.NewGuid();

    protected override bool ScreeningHoldsEveryReport => true;

    protected SignalIntegrationTestBase(PostgisFixture database) : base(database)
    {
    }

    protected ModerationManager Moderation => GetRequiredService<ModerationManager>();
    protected ReportManager ReportManager => GetRequiredService<ReportManager>();
    protected IReportRepository Reports => GetRequiredService<IReportRepository>();
    protected ISignalRepository Signals => GetRequiredService<ISignalRepository>();

    protected sealed record Arranged(AreaTestData City, Category Lighting, Category Roads);

    protected async Task<Arranged> ArrangeAsync()
    {
        await GetRequiredService<CategoryDataSeedContributor>().SeedAsync(new DataSeedContext());
        var city = new AreaTestData();
        var areas = GetRequiredService<IAreaRepository>();
        await WithUnitOfWorkAsync(() => city.InsertAsync(a => areas.InsertAsync(a, autoSave: true)));
        var categories = await WithUnitOfWorkAsync(() => GetRequiredService<IRepository<Category, Guid>>().GetListAsync());
        return new Arranged(city, categories.Single(c => c.Slug == "lighting"), categories.Single(c => c.Slug == "roads"));
    }

    /// <summary>A submitted report <paramref name="northMeters"/> north of the test point.</summary>
    protected async Task<Report> SubmittedAsync(Arranged data, Guid? owner = null, double northMeters = 0, Category? category = null,
        int observedDaysAgo = 1, string title = "Sokak lambası yanmıyor", string description = "Üç gündür akşamları sokak karanlık.")
    {
        var draft = await WithUnitOfWorkAsync(() => ReportManager.CreateDraftAsync(owner ?? Guid.NewGuid(), new ReportDraftInput(
            title, description, (category ?? data.Lighting).Id, null,
            DateTime.UtcNow.AddDays(-observedDaysAgo), ReportVisibility.Public,
            data.City.Latitude + northMeters / 100 * DegreesPer100Meters, data.City.Longitude)));
        await WithUnitOfWorkAsync(async () => await ReportManager.SubmitAsync(await Reports.GetAsync(draft.Id)));
        return draft;
    }

    protected Task ApproveAsync(Report report, Guid? signalId = null) => WithUnitOfWorkAsync(async () =>
        await Moderation.ApproveAsync(await Reports.GetAsync(report.Id), Moderator, null, null, null, signalId));

    protected async Task<Signal> SignalOfAsync(Report report)
    {
        var link = await WithUnitOfWorkAsync(() => Signals.FindActiveLinkAsync(report.Id));
        return await WithUnitOfWorkAsync(() => Signals.GetAsync(link.ShouldNotBeNull().SignalId));
    }

    protected Task<Signal> ReloadAsync(Signal signal) => WithUnitOfWorkAsync(() => Signals.GetAsync(signal.Id));
}
