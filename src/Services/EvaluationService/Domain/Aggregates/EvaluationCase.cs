using EvaluationService.Domain.Events;
using EvaluationService.Domain.ValueObjects;
using SharedKernel.Domain;

namespace EvaluationService.Domain.Aggregates;

public sealed class EvaluationCase : AggregateRoot<Guid>
{
    public Guid ApplicationId { get; private set; }
    public EvaluationOutcome Outcome { get; private set; }
    public decimal Score { get; private set; }
    public decimal? ApprovedAmount { get; private set; }
    public string? RejectionReason { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? CompletedAt { get; private set; }

    private EvaluationCase() { }

    public static EvaluationCase Open(Guid applicationId) =>
        new()
        {
            Id = Guid.NewGuid(),
            ApplicationId = applicationId,
            Outcome = EvaluationOutcome.Pending,
            CreatedAt = DateTimeOffset.UtcNow
        };

    public void Complete(EvaluationOutcome outcome, decimal score,
        decimal? approvedAmount = null, string? reason = null)
    {
        if (Outcome != EvaluationOutcome.Pending)
            throw new InvalidOperationException(
                $"EvaluationCase {Id} is already completed with outcome {Outcome}.");

        Score = score;
        ApprovedAmount = approvedAmount;
        RejectionReason = reason;
        CompletedAt = DateTimeOffset.UtcNow;
        RaiseDomainEvent(new EvaluationCompleted(
            Id, ApplicationId, outcome.ToString(), score,
            approvedAmount, reason, CompletedAt.Value));
    }

    protected override void Apply(DomainEvent domainEvent)
    {
        if (domainEvent is EvaluationCompleted e &&
            Enum.TryParse<EvaluationOutcome>(e.Outcome, out var parsed))
            Outcome = parsed;
    }
}
