using FluentValidation;
using Sinyalio.Constants;
using Sinyalio.Dtos.Categories;

namespace Sinyalio.Validations.Categories;

public class UpdateCategoryMatchingDtoValidator : AbstractValidator<UpdateCategoryMatchingDto>
{
    public UpdateCategoryMatchingDtoValidator()
    {
        RuleFor(x => x.RadiusMeters)
            .InclusiveBetween(CategoryConstants.MinMatchRadiusMeters, CategoryConstants.MaxMatchRadiusMeters)
            .When(x => x.RadiusMeters.HasValue);
        RuleFor(x => x.WindowDays)
            .InclusiveBetween(CategoryConstants.MinMatchWindowDays, CategoryConstants.MaxMatchWindowDays)
            .When(x => x.WindowDays.HasValue);
    }
}
