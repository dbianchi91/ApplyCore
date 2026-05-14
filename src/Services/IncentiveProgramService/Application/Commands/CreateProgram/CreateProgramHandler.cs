using IncentiveProgramService.Application.Abstractions;
using IncentiveProgramService.Domain.Aggregates;
using MediatR;
using SharedKernel.Application;

namespace IncentiveProgramService.Application.Commands.CreateProgram;

public sealed class CreateProgramHandler(IProgramRepository repository)
    : IRequestHandler<CreateProgramCommand, Result<Guid>>
{
    public async Task<Result<Guid>> Handle(CreateProgramCommand request, CancellationToken cancellationToken)
    {
        var exists = await repository.ExistsByCodeAsync(request.Code, cancellationToken);
        if (exists)
            return Result.Failure<Guid>($"A program with code '{request.Code}' already exists.");

        var program = IncentiveProgram.Create(request.Code, request.Title, request.TotalBudget, request.Deadline);
        await repository.SaveAsync(program, cancellationToken);
        return Result.Success(program.Id);
    }
}
