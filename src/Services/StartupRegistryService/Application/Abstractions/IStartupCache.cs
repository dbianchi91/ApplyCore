using StartupRegistryService.Application.Queries.GetStartup;

namespace StartupRegistryService.Application.Abstractions;

public interface IStartupCache
{
    Task<StartupDto?> GetAsync(Guid startupId, CancellationToken cancellationToken = default);
    Task SetAsync(StartupDto dto, CancellationToken cancellationToken = default);
    Task InvalidateAsync(Guid startupId, CancellationToken cancellationToken = default);
}
