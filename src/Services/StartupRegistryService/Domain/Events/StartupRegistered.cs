using SharedKernel.Domain;

namespace StartupRegistryService.Domain.Events;

public sealed record StartupRegistered(Guid StartupId, string LegalName, string VatNumber) : DomainEvent;
