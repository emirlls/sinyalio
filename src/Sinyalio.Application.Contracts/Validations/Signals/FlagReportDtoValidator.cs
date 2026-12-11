using FluentValidation;
using Sinyalio.Dtos.Signals;
using Sinyalio.Constants;

namespace Sinyalio.Validations.Signals;

public class FlagReportDtoValidator : AbstractValidator<FlagReportDto>
{
    public FlagReportDtoValidator()
    {
        RuleFor(x => x.Reason).IsInEnum();
        RuleFor(x => x.Note).MaximumLength(ModerationConstants.FlagNoteMaxLength);
    }
}
