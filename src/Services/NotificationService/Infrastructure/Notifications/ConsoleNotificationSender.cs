using Microsoft.Extensions.Logging;

namespace NotificationService.Infrastructure.Notifications;

public interface INotificationSender
{
    Task SendAsync(string recipientEmail, string subject, string body, CancellationToken cancellationToken = default);
}

public sealed class ConsoleNotificationSender(ILogger<ConsoleNotificationSender> logger) : INotificationSender
{
    public Task SendAsync(string recipientEmail, string subject, string body, CancellationToken cancellationToken = default)
    {
        logger.LogInformation(
            "NOTIFICATION SENT → {Email} | Subject: {Subject} | Body: {Body}",
            recipientEmail, subject, body);
        return Task.CompletedTask;
    }
}
