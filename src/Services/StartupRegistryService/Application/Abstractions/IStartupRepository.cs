using StartupRegistryService.Domain.Aggregates;

namespace StartupRegistryService.Application.Abstractions;

public interface IStartupRepository
{
    Task<Startup?> FindByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<bool> ExistsByVatNumberAsync(string vatNumber, CancellationToken cancellationToken = default);
    Task SaveAsync(Startup startup, CancellationToken cancellationToken = default);
}
