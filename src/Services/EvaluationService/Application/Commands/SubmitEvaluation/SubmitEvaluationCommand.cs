using SharedKernel.Application;

namespace EvaluationService.Application.Commands.SubmitEvaluation;

public sealed record SubmitEvaluationCommand(
    Guid EvaluationId, string Outcome, decimal Score,
    decimal? ApprovedAmount = null, string? Reason = null) : ICommand;
