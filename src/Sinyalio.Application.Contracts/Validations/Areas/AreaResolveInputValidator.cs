using FluentValidation;
using Sinyalio.Dtos.Areas;

namespace Sinyalio.Validations.Areas;

public class AreaResolveInputValidator : AbstractValidator<AreaResolveInput>
{
    public AreaResolveInputValidator()
    {
        RuleFor(x => x.Latitude).InclusiveBetween(-90, 90);
        RuleFor(x => x.Longitude).InclusiveBetween(-180, 180);
    }
}
