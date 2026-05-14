using SharedKernel.Application;

namespace StartupRegistryService.Application.Queries.GetStartup;

public sealed record GetStartupQuery(Guid StartupId) : IQuery<StartupDto>;
