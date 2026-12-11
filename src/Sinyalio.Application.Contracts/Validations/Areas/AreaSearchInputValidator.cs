using FluentValidation;
using Sinyalio.Constants;
using Sinyalio.Dtos.Areas;

namespace Sinyalio.Validations.Areas;

public class AreaSearchInputValidator : AbstractValidator<AreaSearchInput>
{
    public AreaSearchInputValidator()
    {
        RuleFor(x => x.Filter)
            .NotEmpty()
            .Must(f => f.Trim().Length >= AreaConstants.SearchTextMinLength)
            .WithMessage($"'{{PropertyName}}' must have at least {AreaConstants.SearchTextMinLength} letters.")
            .MaximumLength(AreaConstants.SearchTextMaxLength);
        RuleFor(x => x.Type).IsInEnum();
        RuleFor(x => x.MaxResultCount).InclusiveBetween(1, AreaConstants.MaxSearchResultCount);
    }
}
