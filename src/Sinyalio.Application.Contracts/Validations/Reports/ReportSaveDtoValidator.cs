using FluentValidation;
using Sinyalio.Constants;
using Sinyalio.Dtos.Reports;

namespace Sinyalio.Validations.Reports;

public class ReportSaveDtoValidator : AbstractValidator<ReportSaveDto>
{
    public ReportSaveDtoValidator()
    {
        RuleFor(x => x.Title).NotEmpty()
            .Must(t => t.Trim().Length is >= ReportConstants.TitleMinLength and <= ReportConstants.TitleMaxLength)
            .WithMessage($"'{{PropertyName}}' must be {ReportConstants.TitleMinLength}–{ReportConstants.TitleMaxLength} characters.");
        RuleFor(x => x.Description).NotEmpty()
            .Must(d => d.Trim().Length is >= ReportConstants.DescriptionMinLength and <= ReportConstants.DescriptionMaxLength)
            .WithMessage($"'{{PropertyName}}' must be {ReportConstants.DescriptionMinLength}–{ReportConstants.DescriptionMaxLength} characters.");
        RuleFor(x => x.CategoryId).NotEmpty();
        RuleFor(x => x.ObservedAt).NotEmpty();
        RuleFor(x => x.Visibility).IsInEnum();
        RuleFor(x => x.Latitude).InclusiveBetween(-90, 90);
        RuleFor(x => x.Longitude).InclusiveBetween(-180, 180);
    }
}
