using DisbursementService.Domain.Aggregates;
using DisbursementService.Domain.Events;
using DisbursementService.Domain.ValueObjects;
using FluentAssertions;

namespace DisbursementService.Tests.Domain;

public class DisbursementTests
{
    [Fact]
    public void Initiate_CreatesDisbursement_AndRaisesEvent()
    {
        var applicationId = Guid.NewGuid();
        var disbursement = Disbursement.Initiate(applicationId, 50_000m);

        disbursement.ApplicationId.Should().Be(applicationId);
        disbursement.TotalAmount.Should().Be(50_000m);
        disbursement.Status.Should().Be(DisbursementStatus.Pending);
        disbursement.DomainEvents.Should().ContainSingle()
            .Which.Should().BeOfType<DisbursementInitiated>();
    }

    [Fact]
    public void Complete_ChangeStatusToCompleted_AndRaisesEvent()
    {
        var disbursement = Disbursement.Initiate(Guid.NewGuid(), 50_000m);
        disbursement.ClearDomainEvents();
        disbursement.Complete();

        disbursement.Status.Should().Be(DisbursementStatus.Completed);
        disbursement.DomainEvents.Should().ContainSingle()
            .Which.Should().BeOfType<DisbursementCompleted>();
    }

    [Fact]
    public void Fail_ChangeStatusToFailed_AndRaisesEvent()
    {
        var disbursement = Disbursement.Initiate(Guid.NewGuid(), 50_000m);
        disbursement.ClearDomainEvents();
        disbursement.Fail("Legal approval denied.");

        disbursement.Status.Should().Be(DisbursementStatus.Failed);
        disbursement.DomainEvents.Should().ContainSingle()
            .Which.Should().BeOfType<DisbursementFailed>();
    }
}
