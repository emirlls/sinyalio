using System;
using System.Threading;
using System.Threading.Tasks;
using Sinyalio.Dtos.Organizations;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;

namespace Sinyalio.Services.Organizations;

/// <summary>What the current organization records it is doing about a signal in its areas.</summary>
public interface IInstitutionActionAppService : IApplicationService
{
    Task<ListResultDto<InstitutionActionDto>> GetListAsync(Guid signalId, CancellationToken cancellationToken = default);

    Task<InstitutionActionDto> RecordAsync(Guid signalId, RecordInstitutionActionDto input, CancellationToken cancellationToken = default);
}
