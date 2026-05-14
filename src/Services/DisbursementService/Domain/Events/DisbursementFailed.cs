using SharedKernel.Domain;

namespace DisbursementService.Domain.Events;

public sealed record DisbursementFailed(
    Guid DisbursementId, Guid ApplicationId,
    string Reason, DateTimeOffset FailedAt) : DomainEvent;
