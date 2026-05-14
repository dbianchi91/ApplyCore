using SharedKernel.Application;

namespace StartupRegistryService.Application.Commands.RegisterStartup;

public sealed record RegisterStartupCommand(
    string LegalName,
    string VatNumber,
    DateOnly IncorporationDate) : ICommand<Guid>;
