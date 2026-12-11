using FluentValidation;
using Sinyalio.Dtos.Me;

namespace Sinyalio.Validations.Me;

public class DeleteMyAccountDtoValidator : AbstractValidator<DeleteMyAccountDto>
{
    public DeleteMyAccountDtoValidator()
    {
        RuleFor(x => x.Password).NotEmpty().MaximumLength(128);
    }
}
