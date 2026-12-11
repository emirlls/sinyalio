using System;
using System.Threading;
using System.Threading.Tasks;
using Sinyalio.Constants;
using Sinyalio.Entities.Categories;
using Sinyalio.Repositories.Categories;
using Volo.Abp;
using Volo.Abp.Domain.Services;

namespace Sinyalio.Managers.Categories;

/// <summary>Adds categories: two levels only, a slug no other category has, and a place after its siblings.</summary>
public class CategoryManager : DomainService
{
    private readonly ICategoryRepository _categoryRepository;

    public CategoryManager(ICategoryRepository categoryRepository)
    {
        _categoryRepository = categoryRepository;
    }

    public async Task<Category> CreateAsync(Guid? parentId, string name, string? nameEn, string icon, bool isSensitive,
        CancellationToken cancellationToken = default)
    {
        if (parentId is not null)
        {
            var parent = await _categoryRepository.FindAsync(parentId.Value, cancellationToken: cancellationToken);
            if (parent is not { ParentId: null })
            {
                throw new BusinessException(ExceptionCodes.Category.InvalidParent);
            }
        }

        var slug = await UniqueSlugAsync(CategorySlug.From(name), cancellationToken);
        var sortOrder = await _categoryRepository.GetMaxSortOrderAsync(parentId, cancellationToken) + CategoryConstants.SortOrderStep;
        var category = new Category(GuidGenerator.Create(), slug, parentId, icon, sortOrder, isSensitive, name, nameEn);
        return await _categoryRepository.InsertAsync(category, autoSave: true, cancellationToken);
    }

    /// <summary>The slug, or the slug with the first free number after it ("park-lambasi-2").</summary>
    private async Task<string> UniqueSlugAsync(string slug, CancellationToken cancellationToken)
    {
        var candidate = slug;
        for (var number = 2; await _categoryRepository.SlugExistsAsync(candidate, cancellationToken); number++)
        {
            var suffix = $"-{number}";
            candidate = slug[..Math.Min(slug.Length, CategoryConstants.SlugMaxLength - suffix.Length)].TrimEnd('-') + suffix;
        }

        return candidate;
    }
}
