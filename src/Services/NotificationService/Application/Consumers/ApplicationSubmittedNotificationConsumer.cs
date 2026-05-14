using ApplicationService.Contracts;
using MassTransit;
using NotificationService.Infrastructure.Persistence;

namespace NotificationService.Application.Consumers;

public sealed class ApplicationSubmittedNotificationConsumer(IOutboxRepository outbox)
    : IConsumer<ApplicationSubmittedIntegrationEvent>
{
    public async Task Consume(ConsumeContext<ApplicationSubmittedIntegrationEvent> context)
    {
        var msg = context.Message;
        await outbox.EnqueueAsync(new OutboxMessage
        {
            RecipientEmail = $"startup-{msg.StartupId}@applycore.internal",
            Subject = "Application received",
            Body = $"Your application {msg.ApplicationId} for program {msg.ProgramId} has been received and is under review.",
            NotificationType = "ApplicationSubmitted",
            IdempotencyKey = $"app-submitted-{msg.ApplicationId}"
        }, context.CancellationToken);
    }
}
