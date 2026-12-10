using System.Threading;
using System.Threading.Tasks;
using Sinyalio.Dtos.Me;
using Sinyalio.Dtos.Signals;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;

namespace Sinyalio.Services.Me;

/// <summary>The signed-in person's own activity.</summary>
public interface IMyActivityAppService : IApplicationService
{
    Task<MyOverviewDto> GetOverviewAsync(CancellationToken cancellationToken = default);

    /// <summary>Published signals the person follows, most recently observed first.</summary>
    Task<PagedResultDto<SignalSummaryDto>> GetFollowedSignalsAsync(PagedResultRequestDto input, CancellationToken cancellationToken = default);
}
