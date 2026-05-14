using SharedKernel.Application;

namespace EvaluationService.Application.Queries.GetEvaluation;

public sealed record GetEvaluationQuery(Guid EvaluationId) : IQuery<EvaluationDto>;
