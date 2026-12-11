using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Sinyalio.Constants;
using Sinyalio.Dtos.Categories;
using Sinyalio.Entities.Categories;
using Sinyalio.Repositories.Categories;
using Volo.Abp.Application.Dtos;

namespace Sinyalio.Services.Categories;

/// <summary>Public: visitors filter the map by category before signing in.</summary>
[AllowAnonymous]
public class CategoryAppService : SinyalioAppService, ICategoryAppService
{
    private readonly ICategoryRepository _categoryRepository;

    public CategoryAppService(ICategoryRepository categoryRepository)
    {
        _categoryRepository = categoryRepository;
    }

    public virtual async Task<ListResultDto<CategoryDto>> GetListAsync(CancellationToken cancellationToken = default)
    {
        var categories = await _categoryRepository.GetActiveListAsync(cancellationToken);
        return new ListResultDto<CategoryDto>(categories.Select(ToDto).ToList());
    }

    private CategoryDto ToDto(Category category) => new()
    {
        Id = category.Id,
        ParentId = category.ParentId,
        Slug = category.Slug,
        DisplayName = category.NameIn(CultureInfo.CurrentUICulture.TwoLetterISOLanguageName),
        Icon = category.Icon,
        IsSensitive = category.IsSensitive,
        SortOrder = category.SortOrder
    };
}
