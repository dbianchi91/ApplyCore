namespace StartupRegistryService.Application.Queries.GetStartup;

public sealed record StartupDto(
    Guid Id,
    string LegalName,
    string VatNumber,
    DateOnly IncorporationDate,
    string Status,
    DateTimeOffset CreatedAt);
