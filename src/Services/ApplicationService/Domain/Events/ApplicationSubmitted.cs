using SharedKernel.Domain;

namespace ApplicationService.Domain.Events;

public sealed record ApplicationSubmitted(
    Guid ApplicationId, Guid StartupId, Guid ProgramId,
    decimal RequestedAmount, string Pitch,
    DateTimeOffset SubmittedAt) : DomainEvent;
