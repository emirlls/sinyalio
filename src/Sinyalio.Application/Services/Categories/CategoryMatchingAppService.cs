using System;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;
using Sinyalio.Constants;
using Sinyalio.Dtos.Categories;
using Sinyalio.Entities.Categories;
using Sinyalio.Managers.Signals;
using Sinyalio.Permissions.Categories;
using Sinyalio.Repositories.Categories;
using Volo.Abp.Application.Dtos;

namespace Sinyalio.Services.Categories;

[Authorize(CategoryPermissions.Default)]
public class CategoryMatchingAppService : SinyalioAppService, ICategoryMatchingAppService
{
    private readonly ICategoryRepository _categoryRepository;
    private readonly SignalOptions _signalOptions;

    public CategoryMatchingAppService(ICategoryRepository categoryRepository, IOptions<SignalOptions> signalOptions)
    {
        _categoryRepository = categoryRepository;
        _signalOptions = signalOptions.Value;
    }

    public virtual async Task<ListResultDto<CategoryMatchingDto>> GetListAsync(CancellationToken cancellationToken = default)
    {
        var categories = await _categoryRepository.GetActiveListAsync(cancellationToken);
        return new ListResultDto<CategoryMatchingDto>(categories.Select(ToDto).ToList());
    }

    [Authorize(CategoryPermissions.Manage)]
    public virtual async Task<CategoryMatchingDto> UpdateAsync(Guid id, UpdateCategoryMatchingDto input,
        CancellationToken cancellationToken = default)
    {
        var category = await _categoryRepository.GetAsync(id, cancellationToken: cancellationToken);
        category.SetMatching(input.RadiusMeters, input.WindowDays);
        await _categoryRepository.UpdateAsync(category, autoSave: true, cancellationToken);
        return ToDto(category);
    }

    private CategoryMatchingDto ToDto(Category category) => new()
    {
        Id = category.Id,
        ParentId = category.ParentId,
        Slug = category.Slug,
        DisplayName = category.NameIn(CultureInfo.CurrentUICulture.TwoLetterISOLanguageName),
        RadiusMeters = category.MatchRadiusMeters ?? _signalOptions.CandidateRadiusMeters,
        WindowDays = category.MatchWindowDays ?? _signalOptions.CandidateWindowDays,
        HasOverride = category.MatchRadiusMeters.HasValue || category.MatchWindowDays.HasValue
    };
}
