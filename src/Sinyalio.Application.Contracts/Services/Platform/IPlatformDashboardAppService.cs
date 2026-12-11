using System.Threading;
using System.Threading.Tasks;
using Sinyalio.Dtos.Platform;
using Volo.Abp.Application.Services;

namespace Sinyalio.Services.Platform;

/// <summary>The administrators' view of the whole platform.</summary>
public interface IPlatformDashboardAppService : IApplicationService
{
    Task<PlatformDashboardDto> GetAsync(PlatformDashboardInput input, CancellationToken cancellationToken = default);
}
