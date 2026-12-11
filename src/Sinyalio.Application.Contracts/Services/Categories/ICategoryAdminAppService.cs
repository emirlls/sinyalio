using System;
using System.Threading;
using System.Threading.Tasks;
using Sinyalio.Dtos.Categories;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;

namespace Sinyalio.Services.Categories;

/// <summary>Administrators keep the category list. Categories are hidden, never deleted: reports point at them.</summary>
public interface ICategoryAdminAppService : IApplicationService
{
    Task<ListResultDto<CategoryAdminDto>> GetListAsync(CancellationToken cancellationToken = default);

    Task<CategoryAdminDto> CreateAsync(CreateCategoryDto input, CancellationToken cancellationToken = default);

    Task<CategoryAdminDto> UpdateAsync(Guid id, UpdateCategoryDto input, CancellationToken cancellationToken = default);

    /// <summary>Hides a category from reporting and filters, or shows it again; a hidden group hides its subcategories.</summary>
    Task<CategoryAdminDto> SetActiveAsync(Guid id, SetCategoryActiveDto input, CancellationToken cancellationToken = default);
}
