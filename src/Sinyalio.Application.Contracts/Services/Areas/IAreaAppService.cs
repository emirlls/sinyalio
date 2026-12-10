using System.Threading;
using System.Threading.Tasks;
using Sinyalio.Dtos.Areas;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;

namespace Sinyalio.Services.Areas;

public interface IAreaAppService : IApplicationService
{
    Task<ListResultDto<AreaDto>> SearchAsync(AreaSearchInput input, CancellationToken cancellationToken = default);

    Task<ListResultDto<AreaDto>> GetListAsync(AreaListInput input, CancellationToken cancellationToken = default);

    Task<AreaResolutionDto> ResolveAsync(AreaResolveInput input, CancellationToken cancellationToken = default);
}
