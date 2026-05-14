using SharedKernel.Domain;

namespace ApplicationService.Domain.Events;

public sealed record ApplicationStatusUpdated(
    Guid ApplicationId, string NewStatus,
    DateTimeOffset UpdatedAt) : DomainEvent;
