using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Shouldly;
using Sinyalio.Areas;
using Sinyalio.Constants;
using Sinyalio.Media;
using Sinyalio.Data;
using Sinyalio.Dtos.Reports;
using Sinyalio.Entities.Categories;
using Sinyalio.Enums;
using Sinyalio.Repositories.Areas;
using Sinyalio.Security;
using Sinyalio.Services.Reports;
using Volo.Abp;
using Volo.Abp.Content;
using Volo.Abp.Data;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Repositories;
using Xunit;

namespace Sinyalio.Reports;

public class ReportAttachmentTests : SinyalioIntegrationTestBase
{
    public ReportAttachmentTests(PostgisFixture database) : base(database)
    {
    }

    private IMyReportAppService Service => GetRequiredService<IMyReportAppService>();

    private async Task<MyReportDto> CreateDraftAsync(TestUser owner)
    {
        await GetRequiredService<CategoryDataSeedContributor>().SeedAsync(new DataSeedContext());
        var city = new AreaTestData();
        var areas = GetRequiredService<IAreaRepository>();
        await WithUnitOfWorkAsync(() => city.InsertAsync(a => areas.InsertAsync(a, autoSave: true)));
        var lighting = await WithUnitOfWorkAsync(() => GetRequiredService<IRepository<Category, Guid>>().GetAsync(c => c.Slug == "lighting"));
        return await AsUserAsync(owner, () => Service.CreateAsync(new ReportSaveDto
        {
            Title = "Sokak lambası yanmıyor",
            Description = "Üç gündür akşamları sokak karanlık.",
            CategoryId = lighting.Id,
            ObservedAt = DateTime.UtcNow.AddHours(-1),
            Visibility = ReportVisibility.Public,
            Latitude = city.Latitude,
            Longitude = city.Longitude
        }));
    }

    private static ReportAttachmentUploadDto Upload(byte[] bytes, string name = "photo.jpg", string type = "image/jpeg") =>
        new() { File = new RemoteStreamContent(new MemoryStream(bytes), name, type) };

    private static async Task<byte[]> ReadAsync(IRemoteStreamContent content)
    {
        using var buffer = new MemoryStream();
        await content.GetStream().CopyToAsync(buffer);
        return buffer.ToArray();
    }

    [Fact]
    public async Task A_photo_is_stored_without_its_location_and_given_back_to_its_owner()
    {
        var draft = await CreateDraftAsync(TestUsers.Citizen);

        var report = await AsUserAsync(TestUsers.Citizen, () => Service.AddAttachmentAsync(draft.Id, Upload(ImageBytes.Jpeg(640, 480))));

        var attachment = report.Attachments.ShouldHaveSingleItem();
        (attachment.Width, attachment.Height, attachment.ContentType).ShouldBe((640, 480, ReportConstants.JpegContentType));
        var stored = await AsUserAsync(TestUsers.Citizen, async () => await ReadAsync(await Service.GetAttachmentAsync(draft.Id, attachment.Id)));
        ImageBytes.Contains(stored, ImageBytes.GpsMarker).ShouldBeFalse();
        stored.Length.ShouldBe((int)attachment.Size);
    }

    [Fact]
    public async Task A_file_named_like_a_photo_but_holding_something_else_is_refused()
    {
        var draft = await CreateDraftAsync(TestUsers.Citizen);

        var error = await AsUserAsync(TestUsers.Citizen, () => Should.ThrowAsync<BusinessException>(() =>
            Service.AddAttachmentAsync(draft.Id, Upload("<html><script>alert(1)</script></html>"u8.ToArray()))));

        error.Code.ShouldBe(ExceptionCodes.Report.UnsupportedMedia);
    }

    [Fact]
    public async Task A_photo_over_the_size_limit_is_refused()
    {
        var draft = await CreateDraftAsync(TestUsers.Citizen);
        var large = ImageBytes.Jpeg().Concat(new byte[10 * 1024 * 1024]).ToArray();

        var error = await AsUserAsync(TestUsers.Citizen, () => Should.ThrowAsync<BusinessException>(() =>
            Service.AddAttachmentAsync(draft.Id, Upload(large))));

        error.Code.ShouldBe(ExceptionCodes.Report.AttachmentTooLarge);
    }

    [Fact]
    public async Task A_removed_photo_is_gone()
    {
        var draft = await CreateDraftAsync(TestUsers.Citizen);
        var report = await AsUserAsync(TestUsers.Citizen, () => Service.AddAttachmentAsync(draft.Id, Upload(ImageBytes.Png())));
        var attachmentId = report.Attachments.Single().Id;

        await AsUserAsync(TestUsers.Citizen, () => Service.DeleteAttachmentAsync(draft.Id, attachmentId));

        (await AsUserAsync(TestUsers.Citizen, () => Service.GetAsync(draft.Id))).Attachments.ShouldBeEmpty();
        await AsUserAsync(TestUsers.Citizen, () => Should.ThrowAsync<EntityNotFoundException>(() => Service.GetAttachmentAsync(draft.Id, attachmentId)));
    }

    [Fact]
    public async Task Someone_else_cannot_read_or_add_photos()
    {
        var draft = await CreateDraftAsync(TestUsers.Citizen);
        var report = await AsUserAsync(TestUsers.Citizen, () => Service.AddAttachmentAsync(draft.Id, Upload(ImageBytes.Webp())));

        await AsUserAsync(TestUsers.OtherCitizen, async () =>
        {
            await Should.ThrowAsync<EntityNotFoundException>(() => Service.GetAttachmentAsync(draft.Id, report.Attachments.Single().Id));
            await Should.ThrowAsync<EntityNotFoundException>(() => Service.AddAttachmentAsync(draft.Id, Upload(ImageBytes.Png())));
        });
    }
}
