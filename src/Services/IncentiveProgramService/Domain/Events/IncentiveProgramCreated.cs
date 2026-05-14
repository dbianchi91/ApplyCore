using SharedKernel.Domain;

namespace IncentiveProgramService.Domain.Events;

public sealed record IncentiveProgramCreated(
    Guid ProgramId, string Code, string Title, decimal TotalBudget) : DomainEvent;
