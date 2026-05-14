using IncentiveProgramService.Domain.Aggregates;

namespace IncentiveProgramService.Application.Abstractions;

public interface IProgramRepository
{
    Task<IncentiveProgram?> FindByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<bool> ExistsByCodeAsync(string code, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<IncentiveProgram>> GetAllOpenAsync(CancellationToken cancellationToken = default);
    Task SaveAsync(IncentiveProgram program, CancellationToken cancellationToken = default);
}
