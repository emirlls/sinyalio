using System.Threading;
using System.Threading.Tasks;
using Sinyalio.Dtos.Organizations;
using Sinyalio.Dtos.Signals;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;

namespace Sinyalio.Services.Organizations;

/// <summary>Privacy-safe insight into the signals in the current organization's areas.</summary>
public interface IOrganizationInsightAppService : IApplicationService
{
    Task<PagedResultDto<SignalSummaryDto>> GetSignalsAsync(OrganizationSignalListInput input, CancellationToken cancellationToken = default);

    Task<OrganizationSummaryDto> GetSummaryAsync(CancellationToken cancellationToken = default);

    Task<OrganizationTrendDto> GetTrendAsync(CancellationToken cancellationToken = default);

    /// <summary>The filtered signals as CSV; every export is recorded.</summary>
    Task<OrganizationExportFileDto> ExportAsync(OrganizationSignalFilterDto input, CancellationToken cancellationToken = default);
}
