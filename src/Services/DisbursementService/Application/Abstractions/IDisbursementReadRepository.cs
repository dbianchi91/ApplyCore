using DisbursementService.Application.Queries.GetDisbursement;

namespace DisbursementService.Application.Abstractions;

public interface IDisbursementReadRepository
{
    Task<DisbursementDto?> FindDtoByIdAsync(Guid id, CancellationToken cancellationToken = default);
}
