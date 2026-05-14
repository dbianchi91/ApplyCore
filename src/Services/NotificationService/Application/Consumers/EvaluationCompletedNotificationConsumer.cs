using EvaluationService.Contracts;
using MassTransit;
using NotificationService.Infrastructure.Persistence;

namespace NotificationService.Application.Consumers;

public sealed class EvaluationCompletedNotificationConsumer(IOutboxRepository outbox)
    : IConsumer<EvaluationCompletedIntegrationEvent>
{
    public async Task Consume(ConsumeContext<EvaluationCompletedIntegrationEvent> context)
    {
        var msg = context.Message;
        var subject = msg.Outcome == "Approved"
            ? "Congratulations! Your application has been approved"
            : "Application evaluation outcome";
        var body = msg.Outcome == "Approved"
            ? $"Application {msg.ApplicationId} approved. Amount: {msg.ApprovedAmount:C}."
            : $"Application {msg.ApplicationId} outcome: {msg.Outcome}. Reason: {msg.Reason}";

        await outbox.EnqueueAsync(new OutboxMessage
        {
            RecipientEmail = $"startup-{msg.ApplicationId}@applycore.internal",
            Subject = subject,
            Body = body,
            NotificationType = "EvaluationCompleted",
            IdempotencyKey = $"eval-completed-{msg.EvaluationId}"
        }, context.CancellationToken);
    }
}
