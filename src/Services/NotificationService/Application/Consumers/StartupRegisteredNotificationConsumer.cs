using MassTransit;
using NotificationService.Infrastructure.Persistence;
using StartupRegistryService.Contracts;

namespace NotificationService.Application.Consumers;

public sealed class StartupRegisteredNotificationConsumer(IOutboxRepository outbox)
    : IConsumer<StartupRegisteredIntegrationEvent>
{
    public async Task Consume(ConsumeContext<StartupRegisteredIntegrationEvent> context)
    {
        var msg = context.Message;
        await outbox.EnqueueAsync(new OutboxMessage
        {
            RecipientEmail = $"startup-{msg.StartupId}@applycore.internal",
            Subject = "Welcome to ApplyCore",
            Body = $"Startup '{msg.LegalName}' (VAT: {msg.VatNumber}) has been successfully registered.",
            NotificationType = "StartupRegistered",
            IdempotencyKey = $"startup-registered-{msg.StartupId}"
        }, context.CancellationToken);
    }
}
