using System;
using System.Linq;
using System.Threading.Tasks;
using Shouldly;
using Sinyalio.Constants;
using Sinyalio.Dtos.Organizations;
using Sinyalio.Entities.Categories;
using Sinyalio.Entities.Organizations;
using Sinyalio.Entities.Signals;
using Sinyalio.Services.Organizations;
using Volo.Abp;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.MultiTenancy;
using Xunit;

namespace Sinyalio.Organizations;

public class OrganizationInsightTests : OrganizationTestBase
{
    public OrganizationInsightTests(PostgisFixture database) : base(database)
    {
    }

    private IOrganizationInsightAppService Insights => GetRequiredService<IOrganizationInsightAppService>();

    /// <summary>An organization whose owner is set up and whose areas are the given ones.</summary>
    private async Task<(Guid TenantId, Person Owner)> OrganizationOverAsync(params Guid[] areaIds)
    {
        var owner = await ConfirmedPersonAsync();
        var tenantId = await OrganizationOwnedByAsync(owner);
        foreach (var areaId in areaIds)
        {
            await InOrganizationAsync(tenantId, owner, () => Areas.AddAsync(new AddOrganizationAreaDto { AreaId = areaId }));
        }

        return (tenantId, owner);
    }

    /// <summary>A published signal that <paramref name="people"/> different people reported.</summary>
    private async Task<Signal> SignalByAsync(Arranged data, int people, Category? category = null, string title = "Sokak lambası yanmıyor")
    {
        var first = await SubmittedAsync(data, category: category, title: title);
        await ApproveAsync(first);
        var signal = await SignalOfAsync(first);
        for (var i = 1; i < people; i++)
        {
            await ApproveAsync(await SubmittedAsync(data, category: category, title: title), signal.Id);
        }

        return await ReloadAsync(signal);
    }

    private Task<Category> NoiseAsync() =>
        WithUnitOfWorkAsync(async () => await GetRequiredService<IRepository<Category, Guid>>().GetAsync(c => c.Slug == "noise"));

    [Fact]
    public async Task Only_signals_inside_the_organizations_areas_are_listed()
    {
        var here = await ArrangeAsync();
        var elsewhere = await ArrangeAsync();
        var inside = await SignalByAsync(here, 1);
        await SignalByAsync(elsewhere, 1);
        var (tenantId, owner) = await OrganizationOverAsync(here.City.City.Id);

        var list = await InOrganizationAsync(tenantId, owner, () => Insights.GetSignalsAsync(new OrganizationSignalListInput()));

        list.Items.Select(s => s.Id).ShouldBe([inside.Id]);
    }

    [Fact]
    public async Task An_organization_without_areas_sees_nothing()
    {
        var data = await ArrangeAsync();
        await SignalByAsync(data, 5);
        var (tenantId, owner) = await OrganizationOverAsync();

        var list = await InOrganizationAsync(tenantId, owner, () => Insights.GetSignalsAsync(new OrganizationSignalListInput()));
        var summary = await InOrganizationAsync(tenantId, owner, () => Insights.GetSummaryAsync());

        list.TotalCount.ShouldBe(0);
        (summary.HasScope, summary.Total.SignalCount).ShouldBe((false, 0));
    }

    [Fact]
    public async Task Numbers_too_few_people_stand_behind_are_suppressed()
    {
        var data = await ArrangeAsync();
        await SignalByAsync(data, 2);
        var (tenantId, owner) = await OrganizationOverAsync(data.City.City.Id);

        var summary = await InOrganizationAsync(tenantId, owner, () => Insights.GetSummaryAsync());

        summary.Total.Suppressed.ShouldBeTrue();
        summary.Total.SignalCount.ShouldBeNull();
        summary.ByCategory.Single().Signals.Suppressed.ShouldBeTrue();
    }

    [Fact]
    public async Task Numbers_enough_people_stand_behind_are_shown_with_their_trend()
    {
        var data = await ArrangeAsync();
        await SignalByAsync(data, 5);
        var (tenantId, owner) = await OrganizationOverAsync(data.City.City.Id);

        var summary = await InOrganizationAsync(tenantId, owner, () => Insights.GetSummaryAsync());
        var trend = await InOrganizationAsync(tenantId, owner, () => Insights.GetTrendAsync());

        (summary.Total.SignalCount, summary.Open.SignalCount, summary.MinGroupSize).ShouldBe((1, 1, 5));
        trend.Weeks.Count.ShouldBe(12);
        trend.Series.Single().Cells.Sum(c => c.SignalCount ?? 0).ShouldBe(1);
    }

    [Fact]
    public async Task A_sensitive_signal_few_people_stand_behind_is_not_shown_at_all()
    {
        var data = await ArrangeAsync();
        var noise = await NoiseAsync();
        await SignalByAsync(data, 2, noise, "Gece inşaat gürültüsü");
        var crowded = await SignalByAsync(data, 5, noise, "Gece inşaat gürültüsü");
        var (tenantId, owner) = await OrganizationOverAsync(data.City.City.Id);

        var list = await InOrganizationAsync(tenantId, owner, () => Insights.GetSignalsAsync(new OrganizationSignalListInput()));

        list.Items.Select(s => s.Id).ShouldBe([crowded.Id]);
    }

    [Fact]
    public async Task An_export_is_recorded_in_its_own_organization_only()
    {
        var data = await ArrangeAsync();
        await SignalByAsync(data, 1, title: "Lamba, kırık");
        var (tenantA, ownerA) = await OrganizationOverAsync(data.City.City.Id);
        var (tenantB, _) = await OrganizationOverAsync(data.City.City.Id);

        var file = await InOrganizationAsync(tenantA, ownerA, () => Insights.ExportAsync(new OrganizationSignalFilterDto()));

        file.Content.ShouldContain("\"Lamba, kırık\"");
        file.FileName.ShouldEndWith(".csv");
        var exports = GetRequiredService<IRepository<OrganizationExport, Guid>>();
        using (GetRequiredService<ICurrentTenant>().Change(tenantA))
        {
            var recorded = await WithUnitOfWorkAsync(() => exports.GetListAsync());
            recorded.Single().RowCount.ShouldBe(1);
            recorded.Single().UserId.ShouldBe(ownerA.User.Id);
        }

        using (GetRequiredService<ICurrentTenant>().Change(tenantB))
        {
            (await WithUnitOfWorkAsync(() => exports.GetListAsync())).ShouldBeEmpty();
        }
    }

    [Fact]
    public async Task A_member_of_another_organization_cannot_read_its_insights()
    {
        var data = await ArrangeAsync();
        var (tenantA, _) = await OrganizationOverAsync(data.City.City.Id);
        var (_, ownerB) = await OrganizationOverAsync(data.City.City.Id);

        var error = await Should.ThrowAsync<BusinessException>(() => InOrganizationAsync(tenantA, ownerB, () => Insights.GetSummaryAsync()));

        error.Code.ShouldBe(ExceptionCodes.Organization.MembershipRequired);
    }
}
