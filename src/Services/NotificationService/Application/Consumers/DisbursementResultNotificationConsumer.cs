using DisbursementService.Contracts;
using MassTransit;
using NotificationService.Infrastructure.Persistence;

namespace NotificationService.Application.Consumers;

public sealed class DisbursementCompletedNotificationConsumer(IOutboxRepository outbox)
    : IConsumer<DisbursementCompletedIntegrationEvent>
{
    public async Task Consume(ConsumeContext<DisbursementCompletedIntegrationEvent> context)
    {
        var msg = context.Message;
        await outbox.EnqueueAsync(new OutboxMessage
        {
            RecipientEmail = $"startup-{msg.ApplicationId}@applycore.internal",
            Subject = "Disbursement completed",
            Body = $"Disbursement {msg.DisbursementId} for application {msg.ApplicationId} completed on {msg.CompletedAt:yyyy-MM-dd}.",
            NotificationType = "DisbursementCompleted",
            IdempotencyKey = $"disbursement-completed-{msg.DisbursementId}"
        }, context.CancellationToken);
    }
}

public sealed class DisbursementFailedNotificationConsumer(IOutboxRepository outbox)
    : IConsumer<DisbursementFailedIntegrationEvent>
{
    public async Task Consume(ConsumeContext<DisbursementFailedIntegrationEvent> context)
    {
        var msg = context.Message;
        await outbox.EnqueueAsync(new OutboxMessage
        {
            RecipientEmail = $"startup-{msg.ApplicationId}@applycore.internal",
            Subject = "Disbursement failed",
            Body = $"Disbursement for application {msg.ApplicationId} failed. Reason: {msg.Reason}.",
            NotificationType = "DisbursementFailed",
            IdempotencyKey = $"disbursement-failed-{msg.DisbursementId}"
        }, context.CancellationToken);
    }
}
