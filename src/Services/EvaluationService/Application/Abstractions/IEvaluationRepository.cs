using EvaluationService.Domain.Aggregates;

namespace EvaluationService.Application.Abstractions;

public interface IEvaluationRepository
{
    Task<EvaluationCase?> FindByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<EvaluationCase?> FindByApplicationIdAsync(Guid applicationId, CancellationToken cancellationToken = default);
    Task SaveAsync(EvaluationCase evaluationCase, CancellationToken cancellationToken = default);
}
