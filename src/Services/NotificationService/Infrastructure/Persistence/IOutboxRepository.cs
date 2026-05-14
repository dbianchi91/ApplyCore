namespace NotificationService.Infrastructure.Persistence;

public interface IOutboxRepository
{
    Task EnqueueAsync(OutboxMessage message, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<OutboxMessage>> GetPendingAsync(int batchSize, CancellationToken cancellationToken = default);
    Task MarkSentAsync(Guid messageId, CancellationToken cancellationToken = default);
}
