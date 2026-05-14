using SharedKernel.Application;

namespace IncentiveProgramService.Application.Commands.CreateProgram;

public sealed record CreateProgramCommand(
    string Code, string Title, decimal TotalBudget, DateOnly Deadline) : ICommand<Guid>;
