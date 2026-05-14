using IncentiveProgramService.Application.Abstractions;
using MediatR;
using SharedKernel.Application;

namespace IncentiveProgramService.Application.Queries.GetPrograms;

public sealed class GetProgramsHandler(IProgramRepository repository)
    : IRequestHandler<GetProgramsQuery, Result<IReadOnlyList<ProgramDto>>>
{
    public async Task<Result<IReadOnlyList<ProgramDto>>> Handle(
        GetProgramsQuery request, CancellationToken cancellationToken)
    {
        var programs = await repository.GetAllOpenAsync(cancellationToken);
        var dtos = programs.Select(p =>
            new ProgramDto(p.Id, p.Code, p.Title, p.TotalBudget, p.Deadline, p.Status.ToString()))
            .ToList();
        return Result.Success<IReadOnlyList<ProgramDto>>(dtos);
    }
}
