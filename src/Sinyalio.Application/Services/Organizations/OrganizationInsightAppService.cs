using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;
using Sinyalio.Constants;
using Sinyalio.Dtos.Organizations;
using Sinyalio.Dtos.Signals;
using Sinyalio.Entities.Categories;
using Sinyalio.Entities.Organizations;
using Sinyalio.Managers.Organizations;
using Sinyalio.Organizations;
using Sinyalio.Permissions.Organizations;
using Sinyalio.Repositories.Areas;
using Sinyalio.Repositories.Signals;
using Sinyalio.Services.Signals;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Users;

namespace Sinyalio.Services.Organizations;

[Authorize(OrganizationInsightPermissions.Default)]
public class OrganizationInsightAppService : SinyalioAppService, IOrganizationInsightAppService
{
    private readonly OrganizationAccessManager _accessManager;
    private readonly OrganizationScopeProvider _scopeProvider;
    private readonly ISignalRepository _signalRepository;
    private readonly IAreaRepository _areaRepository;
    private readonly IRepository<Category, Guid> _categoryRepository;
    private readonly IRepository<OrganizationExport, Guid> _exportRepository;
    private readonly OrganizationOptions _options;

    public OrganizationInsightAppService(
        OrganizationAccessManager accessManager,
        OrganizationScopeProvider scopeProvider,
        ISignalRepository signalRepository,
        IAreaRepository areaRepository,
        IRepository<Category, Guid> categoryRepository,
        IRepository<OrganizationExport, Guid> exportRepository,
        IOptions<OrganizationOptions> options)
    {
        _accessManager = accessManager;
        _scopeProvider = scopeProvider;
        _signalRepository = signalRepository;
        _areaRepository = areaRepository;
        _categoryRepository = categoryRepository;
        _exportRepository = exportRepository;
        _options = options.Value;
    }

    public virtual async Task<PagedResultDto<SignalSummaryDto>> GetSignalsAsync(OrganizationSignalListInput input,
        CancellationToken cancellationToken = default)
    {
        await _accessManager.EnsureActiveMemberAsync(CurrentUser.GetId(), cancellationToken);
        var query = await _scopeProvider.QueryAsync(input.CategoryId, input.Status, input.From, input.To, cancellationToken);
        var total = await _signalRepository.CountPublishedAsync(query, cancellationToken);
        var signals = await _signalRepository.GetPublishedListAsync(query, input.SkipCount, input.MaxResultCount, cancellationToken);
        var paths = await _areaRepository.GetDisplayPathsAsync(signals.Select(s => s.AreaId).Distinct(), cancellationToken);
        return new PagedResultDto<SignalSummaryDto>(total,
            signals.Select(s => SignalDtoMapper.Fill(new SignalSummaryDto(), s, paths.GetValueOrDefault(s.AreaId, ""))).ToList());
    }

    public virtual async Task<OrganizationSummaryDto> GetSummaryAsync(CancellationToken cancellationToken = default)
    {
        await _accessManager.EnsureActiveMemberAsync(CurrentUser.GetId(), cancellationToken);
        var query = await _scopeProvider.QueryAsync(cancellationToken: cancellationToken);
        var signals = await _signalRepository.GetInsightSignalsAsync(query, cancellationToken);
        var summary = Calculator.Summarize(signals, Clock.Now);
        return new OrganizationSummaryDto
        {
            Total = ToDto(summary.Total),
            Open = ToDto(summary.Open),
            NewThisWeek = ToDto(summary.NewThisWeek),
            LongRunning = ToDto(summary.LongRunning),
            Resolved = ToDto(summary.Resolved),
            ByCategory = summary.ByCategory.Select(c => new CategoryInsightDto { CategoryId = c.CategoryId, Signals = ToDto(c.Cell) }).ToList(),
            MinGroupSize = _options.MinGroupSize,
            HasScope = query.AreaIds is { Count: > 0 }
        };
    }

    public virtual async Task<OrganizationTrendDto> GetTrendAsync(CancellationToken cancellationToken = default)
    {
        await _accessManager.EnsureActiveMemberAsync(CurrentUser.GetId(), cancellationToken);
        var query = await _scopeProvider.QueryAsync(cancellationToken: cancellationToken);
        var signals = await _signalRepository.GetInsightSignalsAsync(query, cancellationToken);
        var trend = Calculator.Trend(signals, Clock.Now, _options.TrendWeeks);
        return new OrganizationTrendDto
        {
            Weeks = trend.Weeks.ToList(),
            Series = trend.Series.Select(s => new CategoryTrendDto { CategoryId = s.CategoryId, Cells = s.Cells.Select(ToDto).ToList() }).ToList()
        };
    }

    [Authorize(OrganizationInsightPermissions.Export)]
    public virtual async Task<OrganizationExportFileDto> ExportAsync(OrganizationSignalFilterDto input, CancellationToken cancellationToken = default)
    {
        await _accessManager.EnsureActiveMemberAsync(CurrentUser.GetId(), cancellationToken);
        var query = await _scopeProvider.QueryAsync(input.CategoryId, input.Status, input.From, input.To, cancellationToken);
        var signals = await _signalRepository.GetPublishedListAsync(query, 0, _options.MaxExportRows, cancellationToken);
        var paths = await _areaRepository.GetDisplayPathsAsync(signals.Select(s => s.AreaId).Distinct(), cancellationToken);
        var categories = (await _categoryRepository.GetListAsync(cancellationToken: cancellationToken))
            .ToDictionary(c => c.Id, c => L[CategoryConstants.NameKey(c.Slug)].Value);

        var content = CsvWriter.Write(
            ["id", "title", "category", "area", "status", "institution_status", "first_observed_at", "last_observed_at", "reports", "contributors"],
            signals.Select(s => new[]
            {
                s.Id.ToString(), s.Title, categories.GetValueOrDefault(s.CategoryId), paths.GetValueOrDefault(s.AreaId),
                s.Status.ToString(), s.InstitutionStatus.ToString(), Iso(s.FirstObservedAt), Iso(s.LastObservedAt),
                s.ReportCount.ToString(CultureInfo.InvariantCulture), s.ContributorCount.ToString(CultureInfo.InvariantCulture)
            }));

        var filter = JsonSerializer.Serialize(input);
        await _exportRepository.InsertAsync(new OrganizationExport(GuidGenerator.Create(), CurrentTenant.Id!.Value, CurrentUser.GetId(),
            filter[..Math.Min(filter.Length, OrganizationExport.MaxFilterLength)], signals.Count), autoSave: true, cancellationToken);
        return new OrganizationExportFileDto { FileName = $"sinyalio-sinyaller-{Clock.Now:yyyy-MM-dd}.csv", Content = content };
    }

    private OrganizationInsightCalculator Calculator => new(_options.MinGroupSize);

    private static InsightCellDto ToDto(InsightCell cell) => new() { SignalCount = cell.SignalCount, Suppressed = cell.Suppressed };

    private static string Iso(DateTime moment) => moment.ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture);
}
