using SharedKernel.Domain;

namespace ApplicationService.Domain.Events;

public sealed record ApplicationRejected(
    Guid ApplicationId, string Reason,
    DateTimeOffset RejectedAt) : DomainEvent;
