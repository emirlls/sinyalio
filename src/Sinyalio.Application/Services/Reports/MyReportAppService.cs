using Sinyalio.Services.Signals;
using Sinyalio.Repositories.Signals;
using Sinyalio.Managers.Signals.Matching;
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
using Volo.Abp.Uow;
using Volo.Abp.Content;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Users;

namespace Sinyalio.Services.Reports;

[Authorize(ReportPermissions.Default)]
public class MyReportAppService : SinyalioAppService, IMyReportAppService
{
    private const int MaxSimilarSignals = 5;

    private readonly IReportRepository _reportRepository;
    private readonly IAreaRepository _areaRepository;
    private readonly ReportManager _reportManager;
    private readonly ReportAttachmentManager _attachmentManager;
    private readonly ISignalRepository _signalRepository;
    private readonly SignalMatcher _signalMatcher;

    public MyReportAppService(
        IReportRepository reportRepository,
        IAreaRepository areaRepository,
        ReportManager reportManager,
        ReportAttachmentManager attachmentManager,
        ISignalRepository signalRepository,
        SignalMatcher signalMatcher)
    {
        _signalRepository = signalRepository;
        _signalMatcher = signalMatcher;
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

        var photos = report.TakeOffPhotos();
        // Saved before the soft delete: ABP marks a soft-deleted row unchanged apart from its deletion fields.
        await _reportRepository.UpdateAsync(report, autoSave: true, cancellationToken);
        await _reportRepository.DeleteAsync(report, autoSave: true, cancellationToken);
        await _attachmentManager.DeleteFilesAsync(photos, cancellationToken);
    }

    [Authorize(ReportPermissions.Manage)]
    public virtual async Task<MyReportDto> SubmitAsync(Guid id, CancellationToken cancellationToken = default)
    {
        // Screening runs when the submission's unit of work completes, and may publish the report at once; the
        // submission completes on its own so the owner is answered with the outcome, not with "waiting".
        using (var submission = UnitOfWorkManager.Begin(new AbpUnitOfWorkOptions { IsTransactional = true }, requiresNew: true))
        {
            await _reportManager.SubmitAsync(await GetOwnedAsync(id, cancellationToken), cancellationToken);
            await submission.CompleteAsync(cancellationToken);
        }

        return await ToDtoAsync(await GetOwnedAsync(id, cancellationToken), cancellationToken);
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
        ReportAttachment attachment;
        await using (var content = input.File.GetStream())
        {
            attachment = await _attachmentManager.AddAsync(report, content, cancellationToken);
        }

        try
        {
            // Saved here, not at the end of the request, so a refused record can take its file with it.
            await _reportRepository.UpdateAsync(report, autoSave: true, cancellationToken);
        }
        catch
        {
            await _attachmentManager.DeleteFilesAsync([attachment], CancellationToken.None);
            throw;
        }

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
    public virtual async Task<ListResultDto<SimilarSignalDto>> GetSimilarSignalsAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var report = await GetOwnedAsync(id, cancellationToken);
        var current = await _signalRepository.FindActiveLinkAsync(report.Id, cancellationToken);
        var matches = await _signalMatcher.FindAsync(new MatchQuery(report.CategoryId, report.SubCategoryId, report.Location, report.Title),
            MaxSimilarSignals + 1, cancellationToken);
        var similar = matches.Where(m => m.Signal.Id != current?.SignalId).Take(MaxSimilarSignals).ToList();
        var paths = await _areaRepository.GetDisplayPathsAsync(similar.Select(m => m.Signal.AreaId), cancellationToken);
        return new ListResultDto<SimilarSignalDto>(similar.Select(m =>
        {
            var dto = SignalDtoMapper.Fill(new SimilarSignalDto(), m.Signal, paths.GetValueOrDefault(m.Signal.AreaId, ""));
            dto.DistanceMeters = ApproximateDistance.Of(m.DistanceMeters);
            return dto;
        }).ToList());
    }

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
        return reports.Select(r => ReportDtoMapper.Fill(new MyReportDto(), r, paths.GetValueOrDefault(r.AreaId, ""))).ToList();
    }

    private static ReportDraftInput ToInput(ReportSaveDto input) => new(
        input.Title, input.Description, input.CategoryId, input.SubCategoryId, input.ObservedAt,
        input.Latitude, input.Longitude);
}
