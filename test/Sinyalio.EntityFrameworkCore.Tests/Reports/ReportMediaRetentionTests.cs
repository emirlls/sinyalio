using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Shouldly;
using Sinyalio.Areas;
using Sinyalio.Data;
using Sinyalio.Dtos.Moderation;
using Sinyalio.Dtos.Reports;
using Sinyalio.Entities.Categories;
using Sinyalio.EntityFrameworkCore;
using Sinyalio.Enums;
using Sinyalio.Managers.Reports;
using Sinyalio.Media;
using Sinyalio.Repositories.Areas;
using Sinyalio.Repositories.Reports;
using Sinyalio.Security;
using Sinyalio.Services.Moderation;
using Sinyalio.Services.Reports;
using Volo.Abp.Content;
using Volo.Abp.Data;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.EntityFrameworkCore;
using Xunit;

namespace Sinyalio.Reports;

/// <summary>Photo files go when their report no longer needs them (REFERENCE_MAPPING §6).</summary>
public class ReportMediaRetentionTests : SinyalioIntegrationTestBase
{
    public ReportMediaRetentionTests(PostgisFixture database) : base(database)
    {
    }

    private IMyReportAppService MyReports => GetRequiredService<IMyReportAppService>();
    private IModerationAppService Moderation => GetRequiredService<IModerationAppService>();
    private ReportMediaCleaner Cleaner => GetRequiredService<ReportMediaCleaner>();

    private async Task<MyReportDto> DraftWithPhotoAsync(TestUser owner)
    {
        await GetRequiredService<CategoryDataSeedContributor>().SeedAsync(new DataSeedContext());
        var city = new AreaTestData();
        var areas = GetRequiredService<IAreaRepository>();
        await WithUnitOfWorkAsync(() => city.InsertAsync(a => areas.InsertAsync(a, autoSave: true)));
        var lighting = await WithUnitOfWorkAsync(() => GetRequiredService<IRepository<Category, Guid>>().GetAsync(c => c.Slug == "lighting"));
        return await AsUserAsync(owner, async () =>
        {
            var draft = await MyReports.CreateAsync(new ReportSaveDto
            {
                Title = "Sokak lambası yanmıyor",
                Description = "Üç gündür akşamları sokak karanlık.",
                CategoryId = lighting.Id,
                ObservedAt = DateTime.UtcNow.AddHours(-1),
                Latitude = city.Latitude,
                Longitude = city.Longitude
            });
            return await MyReports.AddAttachmentAsync(draft.Id, new ReportAttachmentUploadDto
            {
                File = new RemoteStreamContent(new MemoryStream(ImageBytes.Jpeg()), "photo.jpg", "image/jpeg")
            });
        });
    }

    private async Task<Guid> RejectedAsync(int daysAgo)
    {
        var owner = NewCitizen();
        var draft = await DraftWithPhotoAsync(owner);
        await AsUserAsync(owner, () => MyReports.SubmitAsync(draft.Id));
        await AsUserAsync(TestUsers.Moderator, () =>
            Moderation.ReviseAsync(draft.Id, new ReviseReportDto { Publish = false, Reason = ModerationReason.Spam }));
        await WithUnitOfWorkAsync(async () =>
        {
            var context = await GetRequiredService<IDbContextProvider<SinyalioDbContext>>().GetDbContextAsync();
            await context.Database.ExecuteSqlInterpolatedAsync(
                $"UPDATE report_events SET occurred_at = {DateTime.UtcNow.AddDays(-daysAgo)} WHERE report_id = {draft.Id} AND type IN ('Rejected', 'Unpublished')");
        });
        return draft.Id;
    }

    private static TestUser NewCitizen() => new(Guid.NewGuid(), $"citizen{Guid.NewGuid():N}", "Ayşe", "Yılmaz");

    private static string[] FilesOf(Guid reportId)
    {
        var folder = Path.Combine(SinyalioIntegrationTestModule.BlobPath, "host", "report-media", $"{reportId:N}");
        return Directory.Exists(folder) ? Directory.GetFiles(folder, "*", SearchOption.AllDirectories) : [];
    }

    private Task<int> PhotoCountAsync(Guid reportId) => WithUnitOfWorkAsync(async () =>
        (await GetRequiredService<IReportRepository>().GetAsync(reportId, includeDetails: true)).Attachments.Count);

    [Fact]
    public async Task A_deleted_draft_takes_its_photos_with_it()
    {
        var owner = NewCitizen();
        var draft = await DraftWithPhotoAsync(owner);
        FilesOf(draft.Id).ShouldNotBeEmpty();

        await AsUserAsync(owner, () => MyReports.DeleteAsync(draft.Id));

        FilesOf(draft.Id).ShouldBeEmpty();
    }

    [Fact]
    public async Task Photos_of_a_report_rejected_long_ago_are_removed_and_recent_ones_kept()
    {
        var old = await RejectedAsync(daysAgo: 91);
        var recent = await RejectedAsync(daysAgo: 10);

        await WithUnitOfWorkAsync(() => Cleaner.RemoveExpiredAsync());

        (await PhotoCountAsync(old)).ShouldBe(0);
        FilesOf(old).ShouldBeEmpty();
        (await PhotoCountAsync(recent)).ShouldBe(1);
        FilesOf(recent).ShouldNotBeEmpty();
    }
}
