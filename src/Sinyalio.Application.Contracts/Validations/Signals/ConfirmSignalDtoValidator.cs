using System;
using FluentValidation;
using Sinyalio.Constants;
using Sinyalio.Dtos.Signals;

namespace Sinyalio.Validations.Signals;

public class ConfirmSignalDtoValidator : AbstractValidator<ConfirmSignalDto>
{
    private static readonly DateTime Earliest = new(2000, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    public ConfirmSignalDtoValidator()
    {
        RuleFor(x => x.Type).IsInEnum();
        RuleFor(x => x.Comment).MaximumLength(SignalConstants.ConfirmationCommentMaxLength);
        RuleFor(x => x.ObservedAt).GreaterThanOrEqualTo(Earliest).When(x => x.ObservedAt.HasValue);
    }
}
