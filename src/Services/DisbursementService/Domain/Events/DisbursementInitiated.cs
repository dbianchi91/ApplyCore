using SharedKernel.Domain;

namespace DisbursementService.Domain.Events;

public sealed record DisbursementInitiated(
    Guid DisbursementId, Guid ApplicationId,
    decimal TotalAmount, DateTimeOffset InitiatedAt) : DomainEvent;
