namespace EvaluationService.Application.Queries.GetEvaluation;

public sealed record EvaluationDto(
    Guid Id, Guid ApplicationId, string Outcome,
    decimal Score, decimal? ApprovedAmount, string? RejectionReason,
    DateTimeOffset CreatedAt, DateTimeOffset? CompletedAt);
