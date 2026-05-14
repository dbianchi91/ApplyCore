using FluentValidation;

namespace ApplicationService.Application.Commands.SubmitApplication;

public sealed class SubmitApplicationValidator : AbstractValidator<SubmitApplicationCommand>
{
    public SubmitApplicationValidator()
    {
        RuleFor(x => x.StartupId).NotEmpty();
        RuleFor(x => x.ProgramId).NotEmpty();
        RuleFor(x => x.RequestedAmount).GreaterThan(0);
        RuleFor(x => x.Pitch).NotEmpty().MaximumLength(5000);
    }
}
