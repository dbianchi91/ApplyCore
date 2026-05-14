using EvaluationService.Application.Abstractions;
using EvaluationService.Contracts;
using EvaluationService.Domain.ValueObjects;
using MassTransit;
using MediatR;
using SharedKernel.Application;

namespace EvaluationService.Application.Commands.SubmitEvaluation;

public sealed class SubmitEvaluationHandler(
    IEvaluationRepository repository,
    IPublishEndpoint publisher) : IRequestHandler<SubmitEvaluationCommand, Result>
{
    public async Task<Result> Handle(SubmitEvaluationCommand request, CancellationToken cancellationToken)
    {
        var evaluation = await repository.FindByIdAsync(request.EvaluationId, cancellationToken);
        if (evaluation is null)
            return Result.Failure($"Evaluation {request.EvaluationId} not found.");

        if (!Enum.TryParse<EvaluationOutcome>(request.Outcome, out var outcome))
            return Result.Failure($"Invalid outcome: {request.Outcome}");

        evaluation.Complete(outcome, request.Score, request.ApprovedAmount, request.Reason);

        var completedAt = evaluation.CompletedAt!.Value;
        await repository.SaveAsync(evaluation, cancellationToken);

        await publisher.Publish(new EvaluationCompletedIntegrationEvent(
            evaluation.Id, evaluation.ApplicationId,
            request.Outcome, request.Score, request.ApprovedAmount,
            request.Reason, completedAt), cancellationToken);

        return Result.Success();
    }
}
