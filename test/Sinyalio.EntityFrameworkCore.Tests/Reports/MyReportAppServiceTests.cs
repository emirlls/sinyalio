using System;
using System.Linq;
using System.Threading.Tasks;
using Shouldly;
using Sinyalio.Areas;
using Sinyalio.Data;
using Sinyalio.Dtos.Reports;
using Sinyalio.Entities.Categories;
using Sinyalio.Enums;
using Sinyalio.Repositories.Areas;
using Sinyalio.Security;
using Sinyalio.Services.Reports;
using Volo.Abp.Data;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Validation;
using Xunit;

namespace Sinyalio.Reports;

public class MyReportAppServiceTests : SinyalioIntegrationTestBase
{
    protected override bool ScreeningHoldsEveryReport => true;

    public MyReportAppServiceTests(PostgisFixture database) : base(database)
    {
    }

    private IMyReportAppService Service => GetRequiredService<IMyReportAppService>();

    private async Task<ReportSaveDto> ArrangeAsync()
    {
        await GetRequiredService<CategoryDataSeedContributor>().SeedAsync(new DataSeedContext());
        var city = new AreaTestData();
        var areas = GetRequiredService<IAreaRepository>();
        await WithUnitOfWorkAsync(() => city.InsertAsync(a => areas.InsertAsync(a, autoSave: true)));
        var lighting = await WithUnitOfWorkAsync(() => GetRequiredService<IRepository<Category, Guid>>().GetAsync(c => c.Slug == "lighting"));
        var streetLight = await WithUnitOfWorkAsync(() => GetRequiredService<IRepository<Category, Guid>>().GetAsync(c => c.Slug == "street-light"));
        return new ReportSaveDto
        {
            Title = "Sokak lambası yanmıyor",
            Description = "Üç gündür akşamları sokak karanlık.",
            CategoryId = lighting.Id,
            SubCategoryId = streetLight.Id,
            ObservedAt = DateTime.UtcNow.AddHours(-3),
            Visibility = ReportVisibility.Public,
            Latitude = city.Latitude,
            Longitude = city.Longitude
        };
    }

    [Fact]
    public async Task The_owner_drafts_submits_and_reads_back_a_report()
    {
        var input = await ArrangeAsync();

        var draft = await AsUserAsync(TestUsers.Citizen, () => Service.CreateAsync(input));
        var submitted = await AsUserAsync(TestUsers.Citizen, () => Service.SubmitAsync(draft.Id));

        submitted.Status.ShouldBe(ReportStatus.Submitted);
        submitted.ModerationStatus.ShouldBe(ModerationStatus.Pending);
        var read = await AsUserAsync(TestUsers.Citizen, () => Service.GetAsync(draft.Id));
        read.Title.ShouldBe(input.Title);
        read.Latitude.ShouldBe(input.Latitude, 1e-9);
        read.AreaPath.ShouldContain("Mahallesi");
    }

    [Fact]
    public async Task Someone_else_cannot_see_or_touch_the_report()
    {
        var input = await ArrangeAsync();
        var draft = await AsUserAsync(TestUsers.Citizen, () => Service.CreateAsync(input));

        await AsUserAsync(TestUsers.OtherCitizen, async () =>
        {
            await Should.ThrowAsync<EntityNotFoundException>(() => Service.GetAsync(draft.Id));
            await Should.ThrowAsync<EntityNotFoundException>(() => Service.UpdateAsync(draft.Id, input));
            await Should.ThrowAsync<EntityNotFoundException>(() => Service.SubmitAsync(draft.Id));
            await Should.ThrowAsync<EntityNotFoundException>(() => Service.DeleteAsync(draft.Id));
        });
    }

    [Fact]
    public async Task The_list_holds_only_the_owners_reports_newest_first()
    {
        var input = await ArrangeAsync();
        var owner = new TestUser(Guid.NewGuid(), "owner", "Owner", "Test");
        var first = await AsUserAsync(owner, () => Service.CreateAsync(input));
        var second = await AsUserAsync(owner, () => Service.CreateAsync(input));
        await AsUserAsync(TestUsers.OtherCitizen, () => Service.CreateAsync(input));

        var list = await AsUserAsync(owner, () => Service.GetListAsync(new MyReportListInput()));

        list.TotalCount.ShouldBe(2);
        list.Items.Select(r => r.Id).ShouldBe([second.Id, first.Id]);
    }

    [Fact]
    public async Task A_deleted_draft_is_gone_and_a_submitted_report_cannot_be_deleted()
    {
        var input = await ArrangeAsync();
        var draft = await AsUserAsync(TestUsers.Citizen, () => Service.CreateAsync(input));
        var kept = await AsUserAsync(TestUsers.Citizen, () => Service.CreateAsync(input));
        await AsUserAsync(TestUsers.Citizen, () => Service.SubmitAsync(kept.Id));

        await AsUserAsync(TestUsers.Citizen, () => Service.DeleteAsync(draft.Id));

        await AsUserAsync(TestUsers.Citizen, async () =>
        {
            await Should.ThrowAsync<EntityNotFoundException>(() => Service.GetAsync(draft.Id));
            (await Should.ThrowAsync<Volo.Abp.BusinessException>(() => Service.DeleteAsync(kept.Id)))
                .Code.ShouldBe(Constants.ExceptionCodes.Report.NotEditable);
        });
    }

    [Theory]
    [InlineData("Kısa", "Üç gündür akşamları sokak karanlık.", 39)]
    [InlineData("Sokak lambası yanmıyor", "Kısa", 39)]
    [InlineData("Sokak lambası yanmıyor", "Üç gündür akşamları sokak karanlık.", 91)]
    public async Task Invalid_input_is_rejected(string title, string description, double latitude)
    {
        var input = await ArrangeAsync();
        input.Title = title;
        input.Description = description;
        input.Latitude = latitude;

        await AsUserAsync(TestUsers.Citizen, () => Should.ThrowAsync<AbpValidationException>(() => Service.CreateAsync(input)));
    }
}
