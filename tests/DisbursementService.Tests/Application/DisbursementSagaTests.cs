using DisbursementService.Application.Sagas;
using DisbursementService.Contracts;
using EvaluationService.Contracts;
using FluentAssertions;
using MassTransit;
using MassTransit.Testing;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace DisbursementService.Tests.Application;

public class DisbursementSagaTests : IAsyncLifetime
{
    private ServiceProvider _provider = null!;
    private ITestHarness _harness = null!;
    private ISagaStateMachineTestHarness<DisbursementSaga, DisbursementSagaState> _sagaHarness = null!;

    public async Task InitializeAsync()
    {
        _provider = new ServiceCollection()
            .AddMassTransitTestHarness(x =>
            {
                x.AddSagaStateMachine<DisbursementSaga, DisbursementSagaState>()
                    .InMemoryRepository();
            })
            .BuildServiceProvider(true);

        _harness = _provider.GetRequiredService<ITestHarness>();
        _sagaHarness = _provider.GetRequiredService<ISagaStateMachineTestHarness<DisbursementSaga, DisbursementSagaState>>();
        await _harness.Start();
    }

    public async Task DisposeAsync()
    {
        await _harness.Stop();
        await _provider.DisposeAsync();
    }

    [Fact]
    public async Task EvaluationApproved_StartsEligibilityVerification()
    {
        // CorrelationId == ApplicationId (CorrelateById)
        var applicationId = Guid.NewGuid();

        await _harness.Bus.Publish(new EvaluationCompletedIntegrationEvent(
            Guid.NewGuid(), applicationId, "Approved", 90m, 45_000m, null, DateTimeOffset.UtcNow));

        (await _sagaHarness.Consumed.Any<EvaluationCompletedIntegrationEvent>()).Should().BeTrue();

        var sagaInstance = _sagaHarness.Sagas.Select(s => s.CorrelationId == applicationId).FirstOrDefault();
        sagaInstance.Should().NotBeNull();
        sagaInstance!.Saga.CurrentState.Should().Be("EligibilityVerification");
    }

    [Fact]
    public async Task FullHappyPath_ReachesFinalState()
    {
        var applicationId = Guid.NewGuid();

        await _harness.Bus.Publish(new EvaluationCompletedIntegrationEvent(
            Guid.NewGuid(), applicationId, "Approved", 90m, 45_000m, null, DateTimeOffset.UtcNow));

        (await _sagaHarness.Consumed.Any<EvaluationCompletedIntegrationEvent>()).Should().BeTrue();

        // CorrelationId IS the applicationId
        await _harness.Bus.Publish(new EligibilityVerified(applicationId));
        (await _sagaHarness.Consumed.Any<EligibilityVerified>()).Should().BeTrue();

        await _harness.Bus.Publish(new LegalApprovalGranted(applicationId));
        (await _sagaHarness.Consumed.Any<LegalApprovalGranted>()).Should().BeTrue();

        await _harness.Bus.Publish(new PaymentEmitted(applicationId));
        (await _sagaHarness.Consumed.Any<PaymentEmitted>()).Should().BeTrue();

        (await _harness.Published.Any<DisbursementCompletedIntegrationEvent>()).Should().BeTrue();
        var completedEvt = _harness.Published.Select<DisbursementCompletedIntegrationEvent>().FirstOrDefault();
        completedEvt!.Context.Message.ApplicationId.Should().Be(applicationId);
    }
}
