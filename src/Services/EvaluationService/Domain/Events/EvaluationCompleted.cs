using SharedKernel.Domain;

namespace EvaluationService.Domain.Events;

public sealed record EvaluationCompleted(
    Guid EvaluationId, Guid ApplicationId,
    string Outcome, decimal Score, decimal? ApprovedAmount,
    string? Reason, DateTimeOffset CompletedAt) : DomainEvent;
