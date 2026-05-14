namespace StartupRegistryService.Contracts;

public sealed record StartupRegisteredIntegrationEvent(
    Guid StartupId,
    string LegalName,
    string VatNumber,
    DateTimeOffset RegisteredAt);
