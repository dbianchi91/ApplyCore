using SharedKernel.Application;

namespace IncentiveProgramService.Application.Queries.GetPrograms;

public sealed record GetProgramsQuery : IQuery<IReadOnlyList<ProgramDto>>;
