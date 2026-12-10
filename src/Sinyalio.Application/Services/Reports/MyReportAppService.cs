using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Sinyalio.Constants;
using Sinyalio.Dtos.Reports;
using Sinyalio.Entities.Reports;
using Sinyalio.Managers.Reports;
using Sinyalio.Permissions.Reports;
using Sinyalio.Repositories.Areas;
using Sinyalio.Repositories.Reports;
using Volo.Abp;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Content;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Users;

namespace Sinyalio.Services.Reports;

[Authorize(ReportPermissions.Default)]
public class MyReportAppService : SinyalioAppService, IMyReportAppService
{
    private readonly IReportRepository _reportRepository;
    private readonly IAreaRepository _areaRepository;
    private readonly ReportManager _reportManager;
    private readonly ReportAttachmentManager _attachmentManager;

    public MyReportAppService(
        IReportRepository reportRepository,
        IAreaRepository areaRepository,
        ReportManager reportManager,
        ReportAttachmentManager attachmentManager)
    {
        _attachmentManager = attachmentManager;
        _reportRepository = reportRepository;
        _areaRepository = areaRepository;
        _reportManager = reportManager;
    }

    public virtual async Task<PagedResultDto<MyReportDto>> GetListAsync(MyReportListInput input, CancellationToken cancellationToken = default)
    {
        var ownerId = CurrentUser.GetId();
        var total = await _reportRepository.CountOwnedAsync(ownerId, input.Status, cancellationToken);
        var reports = await _reportRepository.GetOwnedListAsync(ownerId, input.Status, input.SkipCount, input.MaxResultCount, cancellationToken);
        return new PagedResultDto<MyReportDto>(total, await ToDtosAsync(reports, cancellationToken));
    }

    public virtual async Task<MyReportDto> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await ToDtoAsync(await GetOwnedAsync(id, cancellationToken), cancellationToken);
    }

    [Authorize(ReportPermissions.Manage)]
    public virtual async Task<MyReportDto> CreateAsync(ReportSaveDto input, CancellationToken cancellationToken = default)
    {
        var report = await _reportManager.CreateDraftAsync(CurrentUser.GetId(), ToInput(input), cancellationToken);
        return await ToDtoAsync(report, cancellationToken);
    }

    [Authorize(ReportPermissions.Manage)]
    public virtual async Task<MyReportDto> UpdateAsync(Guid id, ReportSaveDto input, CancellationToken cancellationToken = default)
    {
        var report = await GetOwnedAsync(id, cancellationToken);
        await _reportManager.UpdateDraftAsync(report, ToInput(input), cancellationToken);
        return await ToDtoAsync(report, cancellationToken);
    }

    [Authorize(ReportPermissions.Manage)]
    public virtual async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var report = await GetOwnedAsync(id, cancellationToken);
        if (report.Status != Enums.ReportStatus.Draft)
        {
            throw new BusinessException(ExceptionCodes.Report.NotEditable);
        }

        await _reportRepository.DeleteAsync(report, cancellationToken: cancellationToken);
    }

    [Authorize(ReportPermissions.Manage)]
    public virtual async Task<MyReportDto> SubmitAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var report = await GetOwnedAsync(id, cancellationToken);
        await _reportManager.SubmitAsync(report, cancellationToken);
        return await ToDtoAsync(report, cancellationToken);
    }

    [Authorize(ReportPermissions.Manage)]
    public virtual async Task<MyReportDto> WithdrawAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var report = await GetOwnedAsync(id, cancellationToken);
        await _reportManager.WithdrawAsync(report, cancellationToken);
        return await ToDtoAsync(report, cancellationToken);
    }

    [Authorize(ReportPermissions.Manage)]
    public virtual async Task<MyReportDto> AddAttachmentAsync(Guid id, ReportAttachmentUploadDto input, CancellationToken cancellationToken = default)
    {
        var report = await GetOwnedAsync(id, cancellationToken);
        await using (var content = input.File.GetStream())
        {
            await _attachmentManager.AddAsync(report, content, cancellationToken);
        }

        await _reportRepository.UpdateAsync(report, cancellationToken: cancellationToken);
        return await ToDtoAsync(report, cancellationToken);
    }

    [Authorize(ReportPermissions.Manage)]
    public virtual async Task DeleteAttachmentAsync(Guid id, Guid attachmentId, CancellationToken cancellationToken = default)
    {
        var report = await GetOwnedAsync(id, cancellationToken);
        await _attachmentManager.RemoveAsync(report, attachmentId, cancellationToken);
        await _reportRepository.UpdateAsync(report, cancellationToken: cancellationToken);
    }

    public virtual async Task<IRemoteStreamContent> GetAttachmentAsync(Guid id, Guid attachmentId, CancellationToken cancellationToken = default)
    {
        var file = await _attachmentManager.GetAsync(await GetOwnedAsync(id, cancellationToken), attachmentId, cancellationToken);
        return new RemoteStreamContent(file.Content, null, file.ContentType);
    }

    /// <summary>The caller's report; anybody else's is "not found" so ids reveal nothing.</summary>
    protected async Task<Report> GetOwnedAsync(Guid id, CancellationToken cancellationToken)
    {
        return await _reportRepository.FindOwnedAsync(id, CurrentUser.GetId(), cancellationToken)
               ?? throw new EntityNotFoundException(typeof(Report), id);
    }

    protected async Task<MyReportDto> ToDtoAsync(Report report, CancellationToken cancellationToken) =>
        (await ToDtosAsync([report], cancellationToken))[0];

    private async Task<List<MyReportDto>> ToDtosAsync(IReadOnlyCollection<Report> reports, CancellationToken cancellationToken)
    {
        var paths = await _areaRepository.GetDisplayPathsAsync(reports.Select(r => r.AreaId), cancellationToken);
        return reports.Select(r => ToDto(r, paths.GetValueOrDefault(r.AreaId, ""))).ToList();
    }

    private static MyReportDto ToDto(Report report, string areaPath) => new()
    {
        Id = report.Id,
        Title = report.Title,
        Description = report.Description,
        CategoryId = report.CategoryId,
        SubCategoryId = report.SubCategoryId,
        ObservedAt = report.ObservedAt,
        Visibility = report.Visibility,
        Status = report.Status,
        ModerationStatus = report.ModerationStatus,
        Latitude = report.Location.Y,
        Longitude = report.Location.X,
        AreaId = report.AreaId,
        AreaPath = areaPath,
        CreationTime = report.CreationTime,
        SubmittedAt = report.SubmittedAt,
        WithdrawnAt = report.WithdrawnAt,
        Attachments = report.Attachments.Select(a => new ReportAttachmentDto
        {
            Id = a.Id,
            ContentType = a.ContentType,
            Size = a.Size,
            Width = a.Width,
            Height = a.Height
        }).ToList()
    };

    private static ReportDraftInput ToInput(ReportSaveDto input) => new(
        input.Title, input.Description, input.CategoryId, input.SubCategoryId, input.ObservedAt, input.Visibility,
        input.Latitude, input.Longitude);
}
