using DisbursementService.Domain.Events;
using DisbursementService.Domain.ValueObjects;
using SharedKernel.Domain;

namespace DisbursementService.Domain.Aggregates;

public sealed class Disbursement : AggregateRoot<Guid>
{
    public Guid ApplicationId { get; private set; }
    public decimal TotalAmount { get; private set; }
    public DisbursementStatus Status { get; private set; }
    public int CurrentTranche { get; private set; }
    public DateTimeOffset InitiatedAt { get; private set; }
    public DateTimeOffset? CompletedAt { get; private set; }
    public string? FailureReason { get; private set; }

    private Disbursement() { }

    public static Disbursement Initiate(Guid applicationId, decimal totalAmount)
    {
        var d = new Disbursement { Id = Guid.NewGuid() };
        d.RaiseDomainEvent(new DisbursementInitiated(d.Id, applicationId, totalAmount, DateTimeOffset.UtcNow));
        return d;
    }

    public void Complete() =>
        RaiseDomainEvent(new DisbursementCompleted(Id, ApplicationId, DateTimeOffset.UtcNow));

    public void Fail(string reason) =>
        RaiseDomainEvent(new DisbursementFailed(Id, ApplicationId, reason, DateTimeOffset.UtcNow));

    public static Disbursement Rehydrate(Guid id, IEnumerable<DomainEvent> events)
    {
        var d = new Disbursement { Id = id };
        foreach (var evt in events) { d.Apply(evt); d.Version++; }
        return d;
    }

    protected override void Apply(DomainEvent domainEvent)
    {
        switch (domainEvent)
        {
            case DisbursementInitiated e:
                ApplicationId = e.ApplicationId;
                TotalAmount = e.TotalAmount;
                Status = DisbursementStatus.Pending;
                InitiatedAt = e.InitiatedAt;
                break;
            case DisbursementCompleted e:
                Status = DisbursementStatus.Completed;
                CompletedAt = e.CompletedAt;
                break;
            case DisbursementFailed e:
                Status = DisbursementStatus.Failed;
                FailureReason = e.Reason;
                break;
        }
    }
}
