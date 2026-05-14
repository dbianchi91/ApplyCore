using FluentValidation;

namespace StartupRegistryService.Application.Commands.RegisterStartup;

public sealed class RegisterStartupValidator : AbstractValidator<RegisterStartupCommand>
{
    public RegisterStartupValidator()
    {
        RuleFor(x => x.LegalName).NotEmpty().MaximumLength(255);
        RuleFor(x => x.VatNumber).NotEmpty().MinimumLength(5).MaximumLength(15);
        RuleFor(x => x.IncorporationDate).LessThanOrEqualTo(DateOnly.FromDateTime(DateTime.UtcNow));
    }
}
