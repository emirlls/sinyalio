using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Shouldly;
using Sinyalio.Areas;
using Sinyalio.Data;
using Sinyalio.Dtos.Moderation;
using Sinyalio.Dtos.Reports;
using Sinyalio.Entities.Categories;
using Sinyalio.Enums;
using Sinyalio.Media;
using Sinyalio.Repositories.Areas;
using Sinyalio.Security;
using Sinyalio.Services.Moderation;
using Sinyalio.Services.Reports;
using Volo.Abp.Content;
using Volo.Abp.Data;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Validation;
using Xunit;

namespace Sinyalio.Moderation;

public class ModerationAppServiceTests : SinyalioIntegrationTestBase
{
    protected override bool ScreeningHoldsEveryReport => true;

    public ModerationAppServiceTests(PostgisFixture database) : base(database)
    {
    }

    private IModerationAppService Moderation => GetRequiredService<IModerationAppService>();
    private IMyReportAppService MyReports => GetRequiredService<IMyReportAppService>();

    private async Task<(AreaTestData City, Category Lighting, MyReportDto Report)> SubmittedAsync(bool submit = true)
    {
        await GetRequiredService<CategoryDataSeedContributor>().SeedAsync(new DataSeedContext());
        var city = new AreaTestData();
        var areas = GetRequiredService<IAreaRepository>();
        await WithUnitOfWorkAsync(() => city.InsertAsync(a => areas.InsertAsync(a, autoSave: true)));
        var lighting = await WithUnitOfWorkAsync(() => GetRequiredService<IRepository<Category, Guid>>().GetAsync(c => c.Slug == "lighting"));
        var report = await AsUserAsync(TestUsers.Citizen, async () =>
        {
            var draft = await MyReports.CreateAsync(new ReportSaveDto
            {
                Title = "Sokak lambası yanmıyor",
                Description = "Üç gündür akşamları sokak karanlık.",
                CategoryId = lighting.Id,
                ObservedAt = DateTime.UtcNow.AddHours(-1),
                Visibility = ReportVisibility.Public,
                Latitude = city.Latitude,
                Longitude = city.Longitude
            });
            await MyReports.AddAttachmentAsync(draft.Id, new ReportAttachmentUploadDto
            {
                File = new RemoteStreamContent(new MemoryStream(ImageBytes.Jpeg()), "photo.jpg", "image/jpeg")
            });
            return submit ? await MyReports.SubmitAsync(draft.Id) : draft;
        });
        return (city, lighting, report);
    }

    [Fact]
    public async Task A_moderator_finds_the_report_in_its_city_and_sees_all_of_it()
    {
        var (city, _, report) = await SubmittedAsync();

        var (queue, review) = await AsUserAsync(TestUsers.Moderator, async () => (
            await Moderation.GetQueueAsync(new ModerationQueueInput { CityId = city.City.Id }),
            await Moderation.GetReportAsync(report.Id)));

        queue.TotalCount.ShouldBe(1);
        queue.Items.ShouldHaveSingleItem().Id.ShouldBe(report.Id);
        queue.Items[0].AttachmentCount.ShouldBe(1);
        (review.Latitude, review.Longitude).ShouldBe((city.Latitude, city.Longitude));
        review.OwnerId.ShouldBe(TestUsers.Citizen.Id);
        review.Attachments.ShouldHaveSingleItem();
        review.Cases.ShouldHaveSingleItem().Status.ShouldBe(ModerationCaseStatus.Open);
        var photo = await AsUserAsync(TestUsers.Moderator, () => Moderation.GetAttachmentAsync(report.Id, review.Attachments[0].Id));
        photo.ContentType.ShouldBe("image/jpeg");
    }

    [Fact]
    public async Task The_owner_sees_why_the_report_was_rejected()
    {
        var (_, _, report) = await SubmittedAsync();

        await AsUserAsync(TestUsers.Moderator, () =>
            Moderation.RejectAsync(report.Id, new ModerationDecisionDto { Reason = ModerationReason.PersonalData, Note = "Plaka görünüyor." }));

        var mine = await AsUserAsync(TestUsers.Citizen, () => MyReports.GetAsync(report.Id));
        (mine.ModerationStatus, mine.ModerationReason, mine.ModerationNote)
            .ShouldBe((ModerationStatus.Rejected, ModerationReason.PersonalData, "Plaka görünüyor."));
    }

    [Fact]
    public async Task Approving_publishes_the_report_for_its_owner()
    {
        var (_, _, report) = await SubmittedAsync();

        var reviewed = await AsUserAsync(TestUsers.Moderator, () => Moderation.ApproveAsync(report.Id, new ApproveReportDto()));

        reviewed.ModerationStatus.ShouldBe(ModerationStatus.Approved);
        reviewed.Cases.ShouldHaveSingleItem().Decision.ShouldBe(ModerationDecision.Approved);
        (await AsUserAsync(TestUsers.Citizen, () => MyReports.GetAsync(report.Id))).ModerationStatus.ShouldBe(ModerationStatus.Approved);
    }

    [Fact]
    public async Task A_moderator_publishes_a_rejected_report_after_all()
    {
        var (_, _, report) = await SubmittedAsync();
        await AsUserAsync(TestUsers.Moderator, () =>
            Moderation.RejectAsync(report.Id, new ModerationDecisionDto { Reason = ModerationReason.Spam }));

        var revised = await AsUserAsync(TestUsers.Moderator, () => Moderation.ReviseAsync(report.Id, new ReviseReportDto { Publish = true }));

        (revised.ModerationStatus, revised.Decision, revised.OwnerOnProbation)
            .ShouldBe((ModerationStatus.Approved, (ModerationDecision?)ModerationDecision.Approved, false));
        revised.SignalId.ShouldNotBeNull();
        revised.Cases.Count.ShouldBe(2);
    }

    [Fact]
    public async Task Taking_a_report_down_needs_a_reason()
    {
        var (_, _, report) = await SubmittedAsync();

        await AsUserAsync(TestUsers.Moderator, () => Should.ThrowAsync<AbpValidationException>(() =>
            Moderation.ReviseAsync(report.Id, new ReviseReportDto { Publish = false })));
    }

    [Fact]
    public async Task A_draft_nobody_submitted_is_not_for_moderators()
    {
        var (_, _, draft) = await SubmittedAsync(submit: false);

        await AsUserAsync(TestUsers.Moderator, () => Should.ThrowAsync<EntityNotFoundException>(() => Moderation.GetReportAsync(draft.Id)));
    }

    [Fact]
    public async Task Decisions_are_validated()
    {
        var (_, _, report) = await SubmittedAsync();

        await AsUserAsync(TestUsers.Moderator, async () =>
        {
            await Should.ThrowAsync<AbpValidationException>(() =>
                Moderation.RequestEditAsync(report.Id, new ModerationDecisionDto { Reason = ModerationReason.Other, Note = new string('x', 1001) }));
            await Should.ThrowAsync<AbpValidationException>(() =>
                Moderation.RejectAsync(report.Id, new ModerationDecisionDto { Reason = (ModerationReason)99 }));
        });
    }
}
