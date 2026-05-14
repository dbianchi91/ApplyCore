using ApplicationService.Domain.Events;
using ApplicationService.Domain.ValueObjects;
using FluentAssertions;
using ApplicationDomain = ApplicationService.Domain.Aggregates.Application;

namespace ApplicationService.Tests.Domain;

public class ApplicationAggregateTests
{
    [Fact]
    public void Submit_CreatesApplication_WithSubmittedStatus_AndRaisesEvent()
    {
        var startupId = Guid.NewGuid();
        var programId = Guid.NewGuid();
        var app = ApplicationDomain.Submit(startupId, programId, 50_000m, "We are innovative.");

        app.StartupId.Should().Be(startupId);
        app.ProgramId.Should().Be(programId);
        app.RequestedAmount.Should().Be(50_000m);
        app.Status.Should().Be(ApplicationStatus.Submitted);
        app.DomainEvents.Should().ContainSingle().Which.Should().BeOfType<ApplicationSubmitted>();
    }

    [Fact]
    public void Approve_ChangesStatusToApproved_AndRaisesEvent()
    {
        var app = ApplicationDomain.Submit(Guid.NewGuid(), Guid.NewGuid(), 50_000m, "pitch");
        app.ClearDomainEvents();
        app.Approve(45_000m);

        app.Status.Should().Be(ApplicationStatus.Approved);
        app.ApprovedAmount.Should().Be(45_000m);
        app.DomainEvents.Should().ContainSingle().Which.Should().BeOfType<ApplicationApproved>();
    }

    [Fact]
    public void Reject_ChangesStatusToRejected_AndRaisesEvent()
    {
        var app = ApplicationDomain.Submit(Guid.NewGuid(), Guid.NewGuid(), 50_000m, "pitch");
        app.ClearDomainEvents();
        app.Reject("Does not meet eligibility.");

        app.Status.Should().Be(ApplicationStatus.Rejected);
        app.DomainEvents.Should().ContainSingle().Which.Should().BeOfType<ApplicationRejected>();
    }

    [Fact]
    public void RehydrateFromEvents_RestoresState()
    {
        var id = Guid.NewGuid();
        var startupId = Guid.NewGuid();
        var programId = Guid.NewGuid();

        var events = new SharedKernel.Domain.DomainEvent[]
        {
            new ApplicationSubmitted(id, startupId, programId, 50_000m, "pitch", DateTimeOffset.UtcNow),
            new ApplicationApproved(id, 45_000m, DateTimeOffset.UtcNow)
        };

        var app = ApplicationDomain.Rehydrate(id, events);

        app.Status.Should().Be(ApplicationStatus.Approved);
        app.ApprovedAmount.Should().Be(45_000m);
        app.Version.Should().Be(2);
    }
}
