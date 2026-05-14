using FluentValidation;

namespace IdentityService.Application.Commands.Register;

public sealed class RegisterUserValidator : AbstractValidator<RegisterUserCommand>
{
    public RegisterUserValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress();
        RuleFor(x => x.Password).NotEmpty().MinimumLength(8);
        RuleFor(x => x.Role).Must(r => r is "Startup" or "Evaluator" or "Admin")
            .WithMessage("Role must be Startup, Evaluator, or Admin.");
    }
}
