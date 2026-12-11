using FluentValidation;
using Sinyalio.Constants;
using Sinyalio.Dtos.Signals;

namespace Sinyalio.Validations.Signals;

public class UpdateSignalTextDtoValidator : AbstractValidator<UpdateSignalTextDto>
{
    public UpdateSignalTextDtoValidator()
    {
        RuleFor(x => x.Title).Must(t => !string.IsNullOrWhiteSpace(t)).WithMessage("The title is required.")
            .Must(t => t is null || t.Trim().Length is >= ReportConstants.TitleMinLength and <= SignalConstants.TitleMaxLength)
            .WithMessage($"The title is {ReportConstants.TitleMinLength}–{SignalConstants.TitleMaxLength} characters.");
        RuleFor(x => x.Summary).MaximumLength(SignalConstants.SummaryMaxLength);
    }
}
