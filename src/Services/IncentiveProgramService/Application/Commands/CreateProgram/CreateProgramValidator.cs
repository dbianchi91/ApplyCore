
using FluentValidation;

namespace IncentiveProgramService.Application.Commands.CreateProgram;

public sealed class CreateProgramValidator : AbstractValidator<CreateProgramCommand>
{
    public CreateProgramValidator()
    {
        RuleFor(x => x.Code).NotEmpty().MaximumLength(50);
        RuleFor(x => x.Title).NotEmpty().MaximumLength(255);
        RuleFor(x => x.TotalBudget).GreaterThan(0);
        RuleFor(x => x.Deadline).GreaterThan(DateOnly.FromDateTime(DateTime.UtcNow));
    }
}
