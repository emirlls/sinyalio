using FluentValidation;
using Sinyalio.Dtos.Signals;

namespace Sinyalio.Validations.Signals;

public class SignalListInputValidator : AbstractValidator<SignalListInput>
{
    public SignalListInputValidator()
    {
        RuleFor(x => x)
            .Must(x => HasBox(x) || (x.MinLatitude is null && x.MaxLatitude is null && x.MinLongitude is null && x.MaxLongitude is null))
            .WithMessage("Give all four corners of the map box, or none.");
        When(HasBox, () =>
        {
            RuleFor(x => x.MinLatitude).InclusiveBetween(-90, 90).LessThanOrEqualTo(x => x.MaxLatitude);
            RuleFor(x => x.MaxLatitude).InclusiveBetween(-90, 90);
            RuleFor(x => x.MinLongitude).InclusiveBetween(-180, 180).LessThanOrEqualTo(x => x.MaxLongitude);
            RuleFor(x => x.MaxLongitude).InclusiveBetween(-180, 180);
        });
        RuleFor(x => x.From).LessThanOrEqualTo(x => x.To).When(x => x.From is not null && x.To is not null);
        RuleForEach(x => x.Statuses).IsInEnum();
        RuleFor(x => x.SkipCount).GreaterThanOrEqualTo(0);
        RuleFor(x => x.MaxResultCount).GreaterThan(0);
    }

    private static bool HasBox(SignalListInput x) =>
        x.MinLatitude is not null && x.MaxLatitude is not null && x.MinLongitude is not null && x.MaxLongitude is not null;
}
