using FluentValidation;
using Sinyalio.Constants;
using Sinyalio.Dtos.Organizations;

namespace Sinyalio.Validations.Organizations;

public class CreateOrganizationDtoValidator : AbstractValidator<CreateOrganizationDto>
{
    public CreateOrganizationDtoValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MinimumLength(OrganizationConstants.MinNameLength).MaximumLength(OrganizationConstants.MaxNameLength);
        RuleFor(x => x.Kind).IsInEnum();
        RuleFor(x => x.OwnerEmail).NotEmpty().EmailAddress().MaximumLength(256);
    }
}

public class AddOrganizationMemberDtoValidator : AbstractValidator<AddOrganizationMemberDto>
{
    public AddOrganizationMemberDtoValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(256);
        RuleFor(x => x.Role).IsInEnum();
    }
}

public class ChangeOrganizationMemberRoleDtoValidator : AbstractValidator<ChangeOrganizationMemberRoleDto>
{
    public ChangeOrganizationMemberRoleDtoValidator()
    {
        RuleFor(x => x.Role).IsInEnum();
    }
}

public class RecordInstitutionActionDtoValidator : AbstractValidator<RecordInstitutionActionDto>
{
    public RecordInstitutionActionDtoValidator()
    {
        RuleFor(x => x.Status).IsInEnum();
        RuleFor(x => x.PublicSummary).NotEmpty()
            .MinimumLength(OrganizationConstants.MinPublicSummaryLength).MaximumLength(OrganizationConstants.MaxPublicSummaryLength);
        RuleFor(x => x.InternalNote).MaximumLength(OrganizationConstants.MaxInternalNoteLength);
    }
}

public class AddOrganizationAreaDtoValidator : AbstractValidator<AddOrganizationAreaDto>
{
    public AddOrganizationAreaDtoValidator()
    {
        RuleFor(x => x.AreaId).NotEmpty();
    }
}
