using System;
using System.Threading;
using System.Threading.Tasks;
using Sinyalio.Dtos.Signals;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;

namespace Sinyalio.Services.Signals;

/// <summary>Published signals for everyone, signed in or not (spec §5.1, §6.3).</summary>
public interface ISignalAppService : IApplicationService
{
    Task<PagedResultDto<SignalSummaryDto>> GetListAsync(SignalListInput input, CancellationToken cancellationToken = default);

    /// <summary>A published signal; one without reports left is not found.</summary>
    Task<SignalDto> GetAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>An area's published signals in figures, over all of them.</summary>
    Task<SignalAreaStatsDto> GetAreaStatsAsync(SignalAreaStatsInput input, CancellationToken cancellationToken = default);

    /// <summary>Moderators: a clearer title and a summary for a published signal.</summary>
    Task<SignalDto> UpdateTextAsync(Guid id, UpdateSignalTextDto input, CancellationToken cancellationToken = default);

    /// <summary>The signal's public reports, most recently observed first.</summary>
    Task<PagedResultDto<PublicSignalReportDto>> GetReportsAsync(Guid id, PagedResultRequestDto input, CancellationToken cancellationToken = default);

    /// <summary>Flags a published report for a moderator; signed-in people only, once each.</summary>
    Task FlagReportAsync(Guid reportId, FlagReportDto input, CancellationToken cancellationToken = default);
}
