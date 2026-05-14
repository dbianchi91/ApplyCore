using SharedKernel.Domain;

namespace DisbursementService.Domain.Events;

public sealed record DisbursementCompleted(
    Guid DisbursementId, Guid ApplicationId,
    DateTimeOffset CompletedAt) : DomainEvent;
