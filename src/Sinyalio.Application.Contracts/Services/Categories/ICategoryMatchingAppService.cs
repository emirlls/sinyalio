using System;
using System.Threading;
using System.Threading.Tasks;
using Sinyalio.Dtos.Categories;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;

namespace Sinyalio.Services.Categories;

/// <summary>How far and how recently a signal may be to match a report, per category (spec §7.1).</summary>
public interface ICategoryMatchingAppService : IApplicationService
{
    Task<ListResultDto<CategoryMatchingDto>> GetListAsync(CancellationToken cancellationToken = default);

    Task<CategoryMatchingDto> UpdateAsync(Guid id, UpdateCategoryMatchingDto input, CancellationToken cancellationToken = default);
}
