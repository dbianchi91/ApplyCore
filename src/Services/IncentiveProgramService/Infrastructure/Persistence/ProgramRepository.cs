using IncentiveProgramService.Application.Abstractions;
using IncentiveProgramService.Domain.Aggregates;
using IncentiveProgramService.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;

namespace IncentiveProgramService.Infrastructure.Persistence;

public sealed class ProgramRepository(ProgramDbContext context) : IProgramRepository
{
    public async Task<IncentiveProgram?> FindByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        await context.Programs.FindAsync([id], cancellationToken);

    public async Task<bool> ExistsByCodeAsync(string code, CancellationToken cancellationToken = default) =>
        await context.Programs.AnyAsync(p => p.Code == code, cancellationToken);

    public async Task<IReadOnlyList<IncentiveProgram>> GetAllOpenAsync(CancellationToken cancellationToken = default) =>
        await context.Programs
            .Where(p => p.Status == ProgramStatus.Open)
            .ToListAsync(cancellationToken);

    public async Task SaveAsync(IncentiveProgram program, CancellationToken cancellationToken = default)
    {
        var entry = context.Entry(program);
        if (entry.State == Microsoft.EntityFrameworkCore.EntityState.Detached)
            context.Programs.Add(program);
        await context.SaveChangesAsync(cancellationToken);
        program.ClearDomainEvents();
    }
}
