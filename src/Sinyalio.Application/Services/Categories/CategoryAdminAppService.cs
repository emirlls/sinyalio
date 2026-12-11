using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Sinyalio.Dtos.Categories;
using Sinyalio.Entities.Categories;
using Sinyalio.Managers.Categories;
using Sinyalio.Permissions.Categories;
using Sinyalio.Repositories.Categories;
using Volo.Abp.Application.Dtos;

namespace Sinyalio.Services.Categories;

[Authorize(CategoryPermissions.Manage)]
public class CategoryAdminAppService : SinyalioAppService, ICategoryAdminAppService
{
    private readonly ICategoryRepository _categoryRepository;
    private readonly CategoryManager _categoryManager;

    public CategoryAdminAppService(ICategoryRepository categoryRepository, CategoryManager categoryManager)
    {
        _categoryRepository = categoryRepository;
        _categoryManager = categoryManager;
    }

    public virtual async Task<ListResultDto<CategoryAdminDto>> GetListAsync(CancellationToken cancellationToken = default)
    {
        var categories = await _categoryRepository.GetAllSortedAsync(cancellationToken);
        return new ListResultDto<CategoryAdminDto>(categories.Select(ToDto).ToList());
    }

    public virtual async Task<CategoryAdminDto> CreateAsync(CreateCategoryDto input, CancellationToken cancellationToken = default)
    {
        var category = await _categoryManager.CreateAsync(input.ParentId, input.Name, input.NameEn, input.Icon, input.IsSensitive,
            cancellationToken);
        return ToDto(category);
    }

    public virtual async Task<CategoryAdminDto> UpdateAsync(Guid id, UpdateCategoryDto input, CancellationToken cancellationToken = default)
    {
        var category = await _categoryRepository.GetAsync(id, cancellationToken: cancellationToken);
        category.Describe(input.Name, input.NameEn, input.Icon, input.IsSensitive, input.SortOrder);
        await _categoryRepository.UpdateAsync(category, autoSave: true, cancellationToken);
        return ToDto(category);
    }

    public virtual async Task<CategoryAdminDto> SetActiveAsync(Guid id, SetCategoryActiveDto input, CancellationToken cancellationToken = default)
    {
        var category = await _categoryRepository.GetAsync(id, cancellationToken: cancellationToken);
        if (input.IsActive)
        {
            category.Activate();
        }
        else
        {
            category.Deactivate();
        }

        await _categoryRepository.UpdateAsync(category, autoSave: true, cancellationToken);
        return ToDto(category);
    }

    private static CategoryAdminDto ToDto(Category category) => new()
    {
        Id = category.Id,
        ParentId = category.ParentId,
        Slug = category.Slug,
        Name = category.Name,
        NameEn = category.NameEn,
        Icon = category.Icon,
        IsSensitive = category.IsSensitive,
        SortOrder = category.SortOrder,
        IsActive = category.IsActive
    };
}
