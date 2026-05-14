using SharedKernel.Domain;

namespace IdentityService.Domain.Events;

public sealed record UserRegistered(Guid UserId, string Email) : DomainEvent;
