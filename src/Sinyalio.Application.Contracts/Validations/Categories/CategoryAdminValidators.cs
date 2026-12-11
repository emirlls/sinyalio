using FluentValidation;
using Sinyalio.Constants;
using Sinyalio.Dtos.Categories;

namespace Sinyalio.Validations.Categories;

public class CreateCategoryDtoValidator : AbstractValidator<CreateCategoryDto>
{
    public CreateCategoryDtoValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(CategoryConstants.NameMaxLength);
        RuleFor(x => x.NameEn).MaximumLength(CategoryConstants.NameMaxLength);
        RuleFor(x => x.Icon).NotEmpty().MaximumLength(CategoryConstants.IconMaxLength).Matches(CategoryConstants.IconPattern);
    }
}

public class UpdateCategoryDtoValidator : AbstractValidator<UpdateCategoryDto>
{
    public UpdateCategoryDtoValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(CategoryConstants.NameMaxLength);
        RuleFor(x => x.NameEn).MaximumLength(CategoryConstants.NameMaxLength);
        RuleFor(x => x.Icon).NotEmpty().MaximumLength(CategoryConstants.IconMaxLength).Matches(CategoryConstants.IconPattern);
        RuleFor(x => x.SortOrder).GreaterThanOrEqualTo(0);
    }
}
