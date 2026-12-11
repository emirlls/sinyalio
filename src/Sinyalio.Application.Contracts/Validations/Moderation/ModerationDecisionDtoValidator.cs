using FluentValidation;
using Sinyalio.Constants;
using Sinyalio.Dtos.Moderation;

namespace Sinyalio.Validations.Moderation;

public class ModerationDecisionDtoValidator : AbstractValidator<ModerationDecisionDto>
{
    public ModerationDecisionDtoValidator()
    {
        RuleFor(x => x.Reason).IsInEnum();
        RuleFor(x => x.Note).MaximumLength(ModerationConstants.NoteMaxLength);
    }
}

public class ApproveReportDtoValidator : AbstractValidator<ApproveReportDto>
{
    public ApproveReportDtoValidator()
    {
        RuleFor(x => x.Note).MaximumLength(ModerationConstants.NoteMaxLength);
        RuleFor(x => x.CategoryId).NotEmpty().When(x => x.SubCategoryId is not null)
            .WithMessage("A subcategory needs its category.");
    }
}

public class ReviseReportDtoValidator : AbstractValidator<ReviseReportDto>
{
    public ReviseReportDtoValidator()
    {
        RuleFor(x => x.Reason).NotNull().When(x => !x.Publish);
        RuleFor(x => x.Reason).IsInEnum();
        RuleFor(x => x.Note).MaximumLength(ModerationConstants.NoteMaxLength);
        RuleFor(x => x.SignalId).Null().When(x => !x.Publish);
    }
}
