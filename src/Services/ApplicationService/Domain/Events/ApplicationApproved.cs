using SharedKernel.Domain;

namespace ApplicationService.Domain.Events;

public sealed record ApplicationApproved(
    Guid ApplicationId, decimal ApprovedAmount,
    DateTimeOffset ApprovedAt) : DomainEvent;
