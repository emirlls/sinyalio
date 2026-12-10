using System.Threading;
using System.Threading.Tasks;
using Sinyalio.Dtos.Categories;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;

namespace Sinyalio.Services.Categories;

public interface ICategoryAppService : IApplicationService
{
    /// <summary>The active categories, top-level groups and their subcategories, by sort order.</summary>
    Task<ListResultDto<CategoryDto>> GetListAsync(CancellationToken cancellationToken = default);
}
