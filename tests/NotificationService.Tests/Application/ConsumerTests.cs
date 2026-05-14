using ApplicationService.Contracts;
using FluentAssertions;
using MassTransit;
using MassTransit.Testing;
using Microsoft.Extensions.DependencyInjection;
using NotificationService.Application.Consumers;
using NotificationService.Infrastructure.Persistence;
using NSubstitute;

namespace NotificationService.Tests.Application;

public class ApplicationSubmittedConsumerTests : IAsyncLifetime
{
    private ServiceProvider _provider = null!;
    private ITestHarness _harness = null!;

    public async Task InitializeAsync()
    {
        var outbox = Substitute.For<IOutboxRepository>();
        _provider = new ServiceCollection()
            .AddSingleton(outbox)
            .AddMassTransitTestHarness(x =>
                x.AddConsumer<ApplicationSubmittedNotificationConsumer>())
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
    public async Task Consume_ApplicationSubmitted_WritesToOutbox()
    {
        var outbox = _provider.GetRequiredService<IOutboxRepository>();

        await _harness.Bus.Publish(new ApplicationSubmittedIntegrationEvent(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 50_000m, DateTimeOffset.UtcNow));

        (await _harness.Consumed.Any<ApplicationSubmittedIntegrationEvent>()).Should().BeTrue();

        await outbox.Received(1).EnqueueAsync(Arg.Any<OutboxMessage>(), Arg.Any<CancellationToken>());
    }
}
