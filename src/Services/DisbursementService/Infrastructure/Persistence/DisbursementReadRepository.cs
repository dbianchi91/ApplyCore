using DisbursementService.Application.Abstractions;
using DisbursementService.Application.Queries.GetDisbursement;
using Microsoft.EntityFrameworkCore;

namespace DisbursementService.Infrastructure.Persistence;

public sealed class DisbursementReadRepository(DisbursementReadDbContext readContext)
    : IDisbursementReadRepository
{
    public async Task<DisbursementDto?> FindDtoByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var model = await readContext.Disbursements
            .AsNoTracking()
            .FirstOrDefaultAsync(d => d.Id == id, cancellationToken);

        if (model is null) return null;

        return new DisbursementDto(
            model.Id, model.ApplicationId,
            model.TotalAmount, model.Status,
            model.CurrentTranche,
            model.InitiatedAt, model.CompletedAt);
    }
}
