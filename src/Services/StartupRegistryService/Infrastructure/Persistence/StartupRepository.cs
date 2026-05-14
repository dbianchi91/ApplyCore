using Microsoft.EntityFrameworkCore;
using StartupRegistryService.Application.Abstractions;
using StartupRegistryService.Domain.Aggregates;

namespace StartupRegistryService.Infrastructure.Persistence;

public sealed class StartupRepository(StartupDbContext context) : IStartupRepository
{
    public async Task<Startup?> FindByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        await context.Startups.FindAsync([id], cancellationToken);

    public async Task<bool> ExistsByVatNumberAsync(string vatNumber, CancellationToken cancellationToken = default) =>
        await context.Startups.AnyAsync(s => s.VatNumber.Value == vatNumber, cancellationToken);

    public async Task SaveAsync(Startup startup, CancellationToken cancellationToken = default)
    {
        var entry = context.Entry(startup);
        if (entry.State == Microsoft.EntityFrameworkCore.EntityState.Detached)
            context.Startups.Add(startup);
        await context.SaveChangesAsync(cancellationToken);
        startup.ClearDomainEvents();
    }
}
