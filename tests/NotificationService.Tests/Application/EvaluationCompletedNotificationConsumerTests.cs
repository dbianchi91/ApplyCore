using EvaluationService.Contracts;
using FluentAssertions;
using MassTransit;
using MassTransit.Testing;
using Microsoft.Extensions.DependencyInjection;
using NotificationService.Application.Consumers;
using NotificationService.Infrastructure.Persistence;
using NSubstitute;

namespace NotificationService.Tests.Application;

public class EvaluationCompletedNotificationConsumerTests : IAsyncLifetime
{
    private ServiceProvider _provider = null!;
    private ITestHarness _harness = null!;

    public async Task InitializeAsync()
    {
        var outbox = Substitute.For<IOutboxRepository>();
        _provider = new ServiceCollection()
            .AddSingleton(outbox)
            .AddMassTransitTestHarness(x =>
                x.AddConsumer<EvaluationCompletedNotificationConsumer>())
            .BuildServiceProvider(true);

        _harness = _provider.GetRequiredService<ITestHarness>();
        await _harness.Start();
    }

    public async Task DisposeAsync()
    {
        await _harness.Stop();
        await _provider.DisposeAsync();
    }

    [Fact]
    public async Task Consume_ApprovedEvaluation_WritesApprovalNotificationToOutbox()
    {
        var outbox = _provider.GetRequiredService<IOutboxRepository>();

        await _harness.Bus.Publish(new EvaluationCompletedIntegrationEvent(
            Guid.NewGuid(), Guid.NewGuid(), "Approved", 90m, 50_000m, null, DateTimeOffset.UtcNow));

        (await _harness.Consumed.Any<EvaluationCompletedIntegrationEvent>()).Should().BeTrue();

        await outbox.Received(1).EnqueueAsync(
            Arg.Is<OutboxMessage>(m =>
                m.NotificationType == "EvaluationCompleted" &&
                m.Subject.Contains("approved")),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Consume_RejectedEvaluation_WritesRejectionNotificationToOutbox()
    {
        var outbox = _provider.GetRequiredService<IOutboxRepository>();

        await _harness.Bus.Publish(new EvaluationCompletedIntegrationEvent(
            Guid.NewGuid(), Guid.NewGuid(), "Rejected", 25m, null, "Below minimum score", DateTimeOffset.UtcNow));

        (await _harness.Consumed.Any<EvaluationCompletedIntegrationEvent>()).Should().BeTrue();

        await outbox.Received(1).EnqueueAsync(
            Arg.Is<OutboxMessage>(m => m.NotificationType == "EvaluationCompleted"),
            Arg.Any<CancellationToken>());
    }
}
