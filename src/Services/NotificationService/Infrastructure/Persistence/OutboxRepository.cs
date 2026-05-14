using Microsoft.EntityFrameworkCore;

namespace NotificationService.Infrastructure.Persistence;

public sealed class OutboxRepository(NotificationDbContext context) : IOutboxRepository
{
    public async Task EnqueueAsync(OutboxMessage message, CancellationToken cancellationToken = default)
    {
        context.OutboxMessages.Add(message);
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<OutboxMessage>> GetPendingAsync(int batchSize,
        CancellationToken cancellationToken = default) =>
        await context.OutboxMessages
            .Where(m => !m.IsSent)
            .OrderBy(m => m.CreatedAt)
            .Take(batchSize)
            .ToListAsync(cancellationToken);

    public async Task MarkSentAsync(Guid messageId, CancellationToken cancellationToken = default)
    {
        var message = await context.OutboxMessages.FindAsync([messageId], cancellationToken);
        if (message is null) return;
        message.IsSent = true;
        message.ProcessedAt = DateTimeOffset.UtcNow;
        await context.SaveChangesAsync(cancellationToken);
    }
}
