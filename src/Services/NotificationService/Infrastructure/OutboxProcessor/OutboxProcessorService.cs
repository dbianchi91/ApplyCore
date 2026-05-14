using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using NotificationService.Infrastructure.Notifications;
using NotificationService.Infrastructure.Persistence;

namespace NotificationService.Infrastructure.OutboxProcessor;

public sealed class OutboxProcessorService(
    IServiceScopeFactory scopeFactory,
    ILogger<OutboxProcessorService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ProcessBatchAsync(stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "Outbox processor error.");
            }

            await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
        }
    }

    private async Task ProcessBatchAsync(CancellationToken cancellationToken)
    {
        using var scope = scopeFactory.CreateScope();
        var outbox = scope.ServiceProvider.GetRequiredService<IOutboxRepository>();
        var sender = scope.ServiceProvider.GetRequiredService<INotificationSender>();

        var pending = await outbox.GetPendingAsync(50, cancellationToken);
        foreach (var message in pending)
        {
            await sender.SendAsync(message.RecipientEmail, message.Subject, message.Body, cancellationToken);
            await outbox.MarkSentAsync(message.Id, cancellationToken);
            logger.LogInformation("Outbox message {Id} processed.", message.Id);
        }
    }
}
