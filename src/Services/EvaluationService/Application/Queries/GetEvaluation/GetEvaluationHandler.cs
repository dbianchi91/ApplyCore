using EvaluationService.Application.Abstractions;
using MediatR;
using SharedKernel.Application;

namespace EvaluationService.Application.Queries.GetEvaluation;

public sealed class GetEvaluationHandler(IEvaluationRepository repository)
    : IRequestHandler<GetEvaluationQuery, Result<EvaluationDto>>
{
    public async Task<Result<EvaluationDto>> Handle(GetEvaluationQuery request, CancellationToken cancellationToken)
    {
        var evaluation = await repository.FindByIdAsync(request.EvaluationId, cancellationToken);
        if (evaluation is null)
            return Result.Failure<EvaluationDto>($"Evaluation {request.EvaluationId} not found.");

        return Result.Success(new EvaluationDto(
            evaluation.Id, evaluation.ApplicationId, evaluation.Outcome.ToString(),
            evaluation.Score, evaluation.ApprovedAmount, evaluation.RejectionReason,
            evaluation.CreatedAt, evaluation.CompletedAt));
    }
}
