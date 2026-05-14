using EvaluationService.Application.Abstractions;
using EvaluationService.Domain.Aggregates;
using Microsoft.EntityFrameworkCore;

namespace EvaluationService.Infrastructure.Persistence;

public sealed class EvaluationRepository(EvaluationDbContext dbContext) : IEvaluationRepository
{
    public async Task<EvaluationCase?> FindByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        await dbContext.EvaluationCases.FirstOrDefaultAsync(e => e.Id == id, cancellationToken);

    public async Task<EvaluationCase?> FindByApplicationIdAsync(Guid applicationId, CancellationToken cancellationToken = default) =>
        await dbContext.EvaluationCases.FirstOrDefaultAsync(e => e.ApplicationId == applicationId, cancellationToken);

    public async Task SaveAsync(EvaluationCase evaluationCase, CancellationToken cancellationToken = default)
    {
        if (dbContext.Entry(evaluationCase).State == EntityState.Detached)
            dbContext.EvaluationCases.Add(evaluationCase);

        await dbContext.SaveChangesAsync(cancellationToken);
        evaluationCase.ClearDomainEvents();
    }
}
