namespace IncentiveProgramService.Application.Queries.GetPrograms;

public sealed record ProgramDto(
    Guid Id, string Code, string Title,
    decimal TotalBudget, DateOnly Deadline, string Status);
