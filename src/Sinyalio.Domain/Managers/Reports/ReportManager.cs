using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Options;
using NetTopologySuite.Geometries;
using Sinyalio.Constants;
using Sinyalio.Entities.Areas;
using Sinyalio.Entities.Categories;
using Sinyalio.Entities.Reports;
using Sinyalio.Enums;
using Sinyalio.Repositories.Areas;
using Sinyalio.Repositories.Reports;
using Volo.Abp;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Domain.Services;

namespace Sinyalio.Managers.Reports;

/// <summary>
/// The rules a report must meet beyond its own state: an active category and subcategory that belong together, a
/// place inside a served area, a believable observation time, the daily submission limit, and its history.
/// </summary>
public class ReportManager : DomainService
{
    /// <summary>Clocks drift; an observation a few minutes "ahead" of the server is still accepted.</summary>
    private static readonly TimeSpan ClockTolerance = TimeSpan.FromMinutes(5);

    private static readonly GeometryFactory Geometry = new(new PrecisionModel(), AreaConstants.Srid);

    private readonly IReportRepository _reportRepository;
    private readonly IRepository<Category, Guid> _categoryRepository;
    private readonly IAreaRepository _areaRepository;
    private readonly IRepository<ReportEvent, Guid> _reportEventRepository;
    private readonly ReportOptions _options;
    private readonly LocationGeneralizer _generalizer;

    public ReportManager(
        IReportRepository reportRepository,
        IRepository<Category, Guid> categoryRepository,
        IAreaRepository areaRepository,
        IRepository<ReportEvent, Guid> reportEventRepository,
        IOptions<ReportOptions> options)
    {
        _reportRepository = reportRepository;
        _categoryRepository = categoryRepository;
        _areaRepository = areaRepository;
        _reportEventRepository = reportEventRepository;
        _options = options.Value;
        _generalizer = new LocationGeneralizer(_options.PublicGridMeters);
    }

    public async Task<Report> CreateDraftAsync(Guid ownerId, ReportDraftInput input, CancellationToken cancellationToken = default)
    {
        var (content, placement) = await PrepareAsync(input, cancellationToken);
        var report = new Report(GuidGenerator.Create(), ownerId, content, placement);
        await _reportRepository.InsertAsync(report, cancellationToken: cancellationToken);
        await RecordAsync(report, ReportEventType.Created, ownerId, cancellationToken);
        return report;
    }

    public async Task UpdateDraftAsync(Report report, ReportDraftInput input, CancellationToken cancellationToken = default)
    {
        var (content, placement) = await PrepareAsync(input, cancellationToken);
        report.UpdateDraft(content, placement);
        await _reportRepository.UpdateAsync(report, cancellationToken: cancellationToken);
    }

    public async Task SubmitAsync(Report report, CancellationToken cancellationToken = default)
    {
        var now = Clock.Now;
        var submitted = await _reportRepository.CountSubmittedSinceAsync(report.OwnerId, now.AddDays(-1), cancellationToken);
        if (submitted >= _options.DailySubmissionLimit)
        {
            throw new BusinessException(ExceptionCodes.Report.DailyLimitReached)
                .WithData("limit", _options.DailySubmissionLimit);
        }

        report.Submit(now);
        await _reportRepository.UpdateAsync(report, cancellationToken: cancellationToken);
        await RecordAsync(report, ReportEventType.Submitted, report.OwnerId, cancellationToken);
    }

    public async Task WithdrawAsync(Report report, CancellationToken cancellationToken = default)
    {
        report.Withdraw(Clock.Now);
        await _reportRepository.UpdateAsync(report, cancellationToken: cancellationToken);
        await RecordAsync(report, ReportEventType.Withdrawn, report.OwnerId, cancellationToken);
    }

    private async Task<(ReportContent, ReportPlacement)> PrepareAsync(ReportDraftInput input, CancellationToken cancellationToken)
    {
        var observedAt = Clock.Normalize(input.ObservedAt);
        var now = Clock.Now;
        if (observedAt > now + ClockTolerance || observedAt < now.AddDays(-_options.MaxObservedAgeDays))
        {
            throw new BusinessException(ExceptionCodes.Report.InvalidObservedAt)
                .WithData("days", _options.MaxObservedAgeDays);
        }

        var sensitive = await CheckCategoryAsync(input.CategoryId, input.SubCategoryId, cancellationToken);
        var location = Geometry.CreatePoint(new Coordinate(input.Longitude, input.Latitude));
        var areas = await _areaRepository.GetContainingAsync(location, cancellationToken);
        if (areas.Count == 0)
        {
            throw new BusinessException(ExceptionCodes.Report.OutsideServiceArea);
        }

        // Areas come smallest first: the neighbourhood when the point has one.
        var area = areas[0];
        var neighborhood = areas.FirstOrDefault(a => a.Type == AreaType.Neighborhood) ?? area;
        var publicLocation = _generalizer.Generalize(location, sensitive ? neighborhood.Center : null);

        var content = new ReportContent(input.Title, input.Description, input.CategoryId, input.SubCategoryId, observedAt, input.Visibility);
        return (content, new ReportPlacement(location, publicLocation, area.Id));
    }

    /// <returns>Whether either category is sensitive.</returns>
    private async Task<bool> CheckCategoryAsync(Guid categoryId, Guid? subCategoryId, CancellationToken cancellationToken)
    {
        var category = await _categoryRepository.FindAsync(categoryId, cancellationToken: cancellationToken);
        if (category is not { IsActive: true, ParentId: null })
        {
            throw new BusinessException(ExceptionCodes.Report.InvalidCategory);
        }

        if (subCategoryId is null)
        {
            return category.IsSensitive;
        }

        var subCategory = await _categoryRepository.FindAsync(subCategoryId.Value, cancellationToken: cancellationToken);
        if (subCategory is null || !subCategory.IsActive || subCategory.ParentId != category.Id)
        {
            throw new BusinessException(ExceptionCodes.Report.InvalidCategory);
        }

        return category.IsSensitive || subCategory.IsSensitive;
    }

    private Task RecordAsync(Report report, ReportEventType type, Guid actorId, CancellationToken cancellationToken) =>
        _reportEventRepository.InsertAsync(new ReportEvent(GuidGenerator.Create(), report.Id, type, actorId, Clock.Now),
            cancellationToken: cancellationToken);
}
