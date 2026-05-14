using ApplicationService.Domain.Events;
using ApplicationService.Domain.ValueObjects;
using SharedKernel.Domain;

namespace ApplicationService.Domain.Aggregates;

public sealed class Application : AggregateRoot<Guid>
{
    public Guid StartupId { get; private set; }
    public Guid ProgramId { get; private set; }
    public decimal RequestedAmount { get; private set; }
    public decimal? ApprovedAmount { get; private set; }
    public string Pitch { get; private set; } = null!;
    public ApplicationStatus Status { get; private set; }
    public DateTimeOffset SubmittedAt { get; private set; }

    private Application() { }

    public static Application Submit(Guid startupId, Guid programId,
        decimal requestedAmount, string pitch)
    {
        var app = new Application { Id = Guid.NewGuid() };
        app.RaiseDomainEvent(new ApplicationSubmitted(
            app.Id, startupId, programId, requestedAmount, pitch, DateTimeOffset.UtcNow));
        return app;
    }

    public void Approve(decimal approvedAmount) =>
        RaiseDomainEvent(new ApplicationApproved(Id, approvedAmount, DateTimeOffset.UtcNow));

    public void Reject(string reason) =>
        RaiseDomainEvent(new ApplicationRejected(Id, reason, DateTimeOffset.UtcNow));

    public void MarkDisbursementFailed() =>
        RaiseDomainEvent(new ApplicationStatusUpdated(Id,
            ApplicationStatus.DisbursementFailed.ToString(), DateTimeOffset.UtcNow));

    public static Application Rehydrate(Guid id, IEnumerable<DomainEvent> events)
    {
        var app = new Application { Id = id };
        foreach (var evt in events)
        {
            app.Apply(evt);
            app.Version++;
        }
        return app;
    }

    protected override void Apply(DomainEvent domainEvent)
    {
        switch (domainEvent)
        {
            case ApplicationSubmitted e:
                StartupId = e.StartupId;
                ProgramId = e.ProgramId;
                RequestedAmount = e.RequestedAmount;
                Pitch = e.Pitch;
                Status = ApplicationStatus.Submitted;
                SubmittedAt = e.SubmittedAt;
                break;
            case ApplicationApproved e:
                ApprovedAmount = e.ApprovedAmount;
                Status = ApplicationStatus.Approved;
                break;
            case ApplicationRejected:
                Status = ApplicationStatus.Rejected;
                break;
            case ApplicationStatusUpdated e when
                Enum.TryParse<ApplicationStatus>(e.NewStatus, out var parsed):
                Status = parsed;
                break;
        }
    }
}
