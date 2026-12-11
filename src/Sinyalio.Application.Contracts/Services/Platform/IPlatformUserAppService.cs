using System;
using System.Threading;
using System.Threading.Tasks;
using Sinyalio.Dtos.Platform;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;

namespace Sinyalio.Services.Platform;

/// <summary>The administrators' view of the user accounts and what each user reported.</summary>
public interface IPlatformUserAppService : IApplicationService
{
    Task<PagedResultDto<PlatformUserDto>> GetListAsync(PlatformUserListInput input, CancellationToken cancellationToken = default);

    Task<PlatformUserDto> GetAsync(Guid id, CancellationToken cancellationToken = default);

    Task<PagedResultDto<PlatformUserReportDto>> GetReportsAsync(Guid id, PagedResultRequestDto input, CancellationToken cancellationToken = default);
}
