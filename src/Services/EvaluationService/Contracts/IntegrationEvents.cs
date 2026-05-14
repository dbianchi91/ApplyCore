namespace EvaluationService.Contracts;

public sealed record EvaluationCompletedIntegrationEvent(
    Guid EvaluationId, Guid ApplicationId,
    string Outcome, decimal Score, decimal? ApprovedAmount,
    string? Reason, DateTimeOffset CompletedAt);
